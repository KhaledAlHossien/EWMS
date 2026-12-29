using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Quantities.Commands.Create;
using Application.Features.EngineeringSupervision.Quantities.Commands.Delete;
using Application.Features.EngineeringSupervision.Quantities.Commands.ImportLines;
using Application.Features.EngineeringSupervision.Quantities.Commands.Update;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetAll;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetById;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetSummary;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetTemplate;
using Application.Interfaces.EngineeringSupervision;
using ClosedXML.Excel;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>محاضر حصر الكميات: بنودها من العقد، أثرها في المتراكم عند الأرشفة، تنبيه 80%، وملف Excel</summary>
public sealed class SupervisionQuantityTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private Task<SupervisionQuantityReportDto> Get(int id, bool allItems = false, int user = Head) => _w.As(user, new GetSupervisionQuantityReportByIdQuery(id, allItems));

    private Task<SupervisionQuantitySummaryDto> Summary(int contractId, int user = Head) => _w.As(user, new GetSupervisionQuantitySummaryQuery(contractId));

    /// <summary>عقد قيمته 10,000: بند 100 × 40 وبند 60 × 100</summary>
    private async Task<(SupervisionContractDto Contract, int First, int Second)> Running(int startedDaysAgo = 80)
    {
        var contract = await _w.AddRunning((await _w.Open()).Id, startedDaysAgo, Item("1.1", 100, 40), Item("1.2", 60, 100));
        Assert.Equal(10_000m, contract.Value);
        return (contract, contract.Items[0].Id, contract.Items[1].Id);
    }

    [Fact]
    public async Task Archived_reports_make_the_measured_progress()
    {
        var (contract, first, second) = await Running();
        var draft = await _w.AddQuantities(QuantityForm(contract.Id, Day(-80), Day(-50), (first, 50), (second, 6)));
        Assert.Equal((26m, 2600m, 2), (draft.MeasuredPercent, draft.ExecutedValue, draft.Lines.Count));   // ما ستكون عليه إن أُرشفت
        Assert.Empty(draft.Document.Warnings);
        Assert.Equal((0, null), ((await Summary(contract.Id)).ReportsCount, (await Summary(contract.Id)).MeasuredPercent));
        Assert.Null((await _w.Contract(contract.Id)).FollowUp.ProgressPercent);

        await _w.Archive(draft.Document.Id);
        var next = await _w.Measured(contract.Id, Day(-50), Day(-20), (first, 30), (second, 12));
        var summary = await Summary(contract.Id);
        Assert.Equal((2, next.Document.Id, 10_000m, 50m, 5000m, false), (summary.ReportsCount, summary.LastReportId, summary.ItemsValue, summary.MeasuredPercent, summary.ExecutedValue, summary.HasFinalReport));
        Assert.Equal([(80m, 20m, 0m, 80m, 3200m), (18m, 42m, 0m, 30m, 1800m)],
            summary.Items.Select(i => (i.ExecutedQuantity, i.RemainingQuantity, i.OverrunQuantity, i.ExecutedPercent, i.ExecutedValue)));
        var followed = (await _w.Contract(contract.Id)).FollowUp;
        Assert.Equal((50m, true, Day(-20), 5000m), (followed.ProgressPercent, followed.ProgressIsMeasured, followed.MeasuredAt, followed.ExecutedValue));

        // محضر أقدم يُؤرشف متأخراً يدخل في موضعه، ويُعاد حساب ما بعده
        var missing = await _w.Measured(contract.Id, Day(-60), Day(-49), (second, 6));
        Assert.Equal((32m, 56m), ((await Get(missing.Document.Id)).MeasuredPercent, (await Get(next.Document.Id)).MeasuredPercent));
        Assert.Equal((50m, 80m), ((await Get(next.Document.Id)).Lines[0].PreviousQuantity, (await Get(next.Document.Id)).Lines[0].TotalQuantity));
        // والتراجع عنه يعيدها
        await _w.ToDraft(missing.Document.Id);
        Assert.Equal(50m, (await Get(next.Document.Id)).MeasuredPercent);
        Assert.Null(_w.Read(db => db.SupervisionQuantityReports.Single(r => r.DocumentId == missing.Document.Id).MeasuredPercent));

        // تراكمي يصحّح الإجمالي
        var form = QuantityForm(contract.Id, Day(-80), Day(-5), (first, 90));
        form.IsCumulative = form.IsFinal = true;
        var final = await _w.AddQuantities(form);
        Assert.Equal((80m, 90m), (final.Lines[0].PreviousQuantity, final.Lines[0].TotalQuantity));
        await _w.Archive(final.Document.Id);
        Assert.Equal((54m, true), ((await Summary(contract.Id)).MeasuredPercent, (await Summary(contract.Id)).HasFinalReport));
    }

    [Fact]
    public async Task Eighty_percent_of_the_quantities_is_told_once()
    {
        var (contract, first, second) = await Running();
        List<string> Told() => _w.NotesOf(Follower).Where(n => n.Type == NotificationType.SupervisionQuantitiesConsumed).Select(n => n.Message).ToList();
        await _w.Measured(contract.Id, Day(-80), Day(-60), (first, 100), (second, 39));   // 4000 + 3900 = 79%
        Assert.Empty(Told());
        var crossing = await _w.Measured(contract.Id, Day(-60), Day(-40), (second, 1));
        Assert.Contains("بلغ المنفَّذ 80% من كمياته", Assert.Single(Told()), StringComparison.Ordinal);
        await _w.Measured(contract.Id, Day(-40), Day(-20), (second, 5));
        Assert.Single(Told());   // مرة واحدة ما دام فوقها
        // نزل عنها ثم بلغها ثانية
        await _w.ToDraft(crossing.Document.Id);
        await _w.As(Head, new UpdateSupervisionQuantityReportCommand(crossing.Document.Id, QuantityForm(contract.Id, Day(-60), Day(-40), (second, 0))));
        await _w.Archive(crossing.Document.Id);
        Assert.Single(Told());
        Assert.NotNull(_w.Read(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).QuantityAlertAt));   // 84% ما زالت فوقها

        // عقد بقيمة إجمالية: من النسبة المكتوبة
        var lump = await _w.AddRunning(contract.ProjectId, 50);
        var form = QuantityForm(lump.Id, Day(-50), Day(-10));
        form.ProgressPercent = 80;
        var report = await _w.AddQuantities(form);
        await _w.Archive(report.Document.Id);
        Assert.Equal(2, Told().Count);
        Assert.Equal((80m, false, null), ((await _w.Contract(lump.Id)).FollowUp.ProgressPercent, (await _w.Contract(lump.Id)).FollowUp.ProgressIsMeasured, (await Get(report.Document.Id)).MeasuredPercent));
    }

    [Fact]
    public async Task Odd_quantities_are_accepted_with_warnings()
    {
        var (contract, first, second) = await Running(60);
        await _w.Measured(contract.Id, Day(-60), Day(-30), (first, 90), (second, 10));
        var form = QuantityForm(contract.Id, Day(-65), Day(-10));
        form.ProgressPercent = 70;
        form.Lines =
        [
            new() { ContractItemId = first, SupervisionQuantity = 20, ExecutionQuantity = 25, Note = " قياس مشترك " },
            new() { ContractItemId = second, ContractorQuantity = 30 }
        ];
        var report = await _w.AddQuantities(form);
        Assert.Equal((10m, 110m), (report.Lines[0].OverrunQuantity, report.Lines[0].TotalQuantity));
        Assert.Equal((null, 10m, "قياس مشترك"), (report.Lines[1].MeasuredQuantity, report.Lines[1].TotalQuantity, report.Lines[0].Note));
        Assert.Equal(
        [
            $"الفترة تبدأ قبل مباشرة العقد ({Day(-60):yyyy/MM/dd})",
            $"الفترة تتداخل مع المحضر {_w.Read(db => db.SupervisionDocuments.First(d => d.Kind == SupervisionDocumentKind.QuantityReport).Number)} ({Day(-60):yyyy/MM/dd} – {Day(-30):yyyy/MM/dd}) — قد تُحسب كمية مرتين",
            "بنود تجاوز المنفَّذ منها كمية العقد: 1 (1.1)",
            "بنود كتب كميتها المقاول وحده ولا تُحسب: 1 (1.2)",
            "بنود اختلف فيها قياس فريق التنفيذ عن قياس فريق الإشراف (المعتمد): 1 (1.1)",
            "نسبة الإنجاز المكتوبة (70%) غير المحسوبة من البنود (50%)"
        ], report.Document.Warnings);

        form.IsCumulative = true;
        var cumulative = await _w.As(Head, new UpdateSupervisionQuantityReportCommand(report.Document.Id, form));
        Assert.Contains("بنود كميتها التراكمية أقل مما قبلها (هل هي كميات الفترة وحدها؟): 1 (1.1)", cumulative.Document.Warnings);
        Assert.DoesNotContain(cumulative.Document.Warnings, w => w.Contains("تتداخل"));
        var empty = QuantityForm(contract.Id, Day(-9), Day(-1));
        Assert.Contains("لا بنود في المحضر ولا نسبة إنجاز", Assert.Single((await _w.AddQuantities(empty)).Document.Warnings), StringComparison.Ordinal);
        // فترتان متتاليتان تشتركان في يوم ليستا متداخلتين
        Assert.Empty((await _w.AddQuantities(QuantityForm(contract.Id, Day(-30), Day(-20), (first, 1)))).Document.Warnings);
    }

    [Fact]
    public async Task A_report_is_checked_and_archived_only_after_commencement()
    {
        var project = await _w.Open();
        var contract = await _w.AddCertified(project.Id, -30, Item("1.1", 100, 40));
        var foreign = await _w.AddRunning(project.Id, 20, Item("9.9", 5, 5));
        async Task Refused(string message, Action<SupervisionQuantityReportFormDto> change)
        {
            var form = QuantityForm(contract.Id, Day(-20), Day(-10), (contract.Items[0].Id, 5));
            change(form);
            Assert.Contains(message, (await Assert.ThrowsAnyAsync<Exception>(() => _w.AddQuantities(form))).Message, StringComparison.Ordinal);
        }
        await Refused("قبل بدايتها", f => f.PeriodTo = Day(-21));
        await Refused("لا تكون في المستقبل", f => f.PeriodTo = Day(1));
        await Refused("بند غير موجود في هذا العقد", f => f.Lines![0].ContractItemId = foreign.Items[0].Id);
        await Refused("بند مكرر", f => f.Lines!.Add(new() { ContractItemId = contract.Items[0].Id, SupervisionQuantity = 1 }));
        await Refused("اكتب كمية واحدة على الأقل", f => f.Lines![0].SupervisionQuantity = null);
        await Refused("كمية فريق الإشراف رقم غير سالب", f => f.Lines![0].SupervisionQuantity = -1);
        await Refused("بثلاث منازل عشرية", f => f.Lines![0].SupervisionQuantity = 1.2345m);
        await Refused("نسبة الإنجاز بين 0 و100", f => f.ProgressPercent = 101);
        await Refused("رقم التقرير المرحلي", f => f.StageNumber = 0);
        await Refused("اختر العقد", f => f.ContractId = 0);

        var report = await _w.AddQuantities(QuantityForm(contract.Id, Day(-20), Day(-10), (contract.Items[0].Id, 5)));
        await _w.Scan(report.Document.Id);
        Assert.Contains("لم تُسجَّل مباشرة هذا العقد", (await Get(report.Document.Id)).Document.ArchiveBlockedReason, StringComparison.Ordinal);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Archive(report.Document.Id));
        var order = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.Commencement, contract.Id, Day(-25)));
        await _w.Archive(order.Id);
        await _w.Archive(report.Document.Id);
        // محضر مؤرشف يمنع التراجع عن المباشرة
        Assert.Contains("محضر حصر كميات", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.ToDraft(order.Id))).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Changes_are_logged_and_only_a_draft_changes()
    {
        var (contract, first, second) = await Running();
        var report = await _w.AddQuantities(QuantityForm(contract.Id, Day(-20), Day(-10), (first, 5)));
        var form = QuantityForm(contract.Id, Day(-20), Day(-10), (first, 7), (second, 1));
        form.StageNumber = 3;
        form.RowVersion = report.Document.RowVersion;
        var updated = await _w.As(Head, new UpdateSupervisionQuantityReportCommand(report.Document.Id, form));
        Assert.Equal((3, 2, report.Lines[0].Id), (updated.StageNumber, updated.LinesCount, updated.Lines[0].Id));   // السطر نفسه عُدّل
        Assert.Contains("البنود: أُضيف 1، عُدّل 1", _w.LogOf(SupervisionEntityType.Document, report.Document.Id).Last().Details, StringComparison.Ordinal);
        await Assert.ThrowsAsync<SupervisionConflictException>(() => _w.As(Head, new UpdateSupervisionQuantityReportCommand(report.Document.Id, form)));   // نسخة قديمة
        form.Lines = null;   // بلا تغيير
        form.RowVersion = null;
        Assert.Equal(2, (await _w.As(Head, new UpdateSupervisionQuantityReportCommand(report.Document.Id, form))).LinesCount);
        form.Lines = [new() { ContractItemId = second, SupervisionQuantity = 2 }];
        Assert.Equal("1.2", Assert.Single((await _w.As(Head, new UpdateSupervisionQuantityReportCommand(report.Document.Id, form))).Lines).Code);

        await _w.Archive(report.Document.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new UpdateSupervisionQuantityReportCommand(report.Document.Id, form)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionQuantityReportCommand(report.Document.Id)));
        var draft = await _w.AddQuantities(QuantityForm(contract.Id, Day(-9), Day(-1), (first, 5)));
        await _w.As(Head, new DeleteSupervisionQuantityReportCommand(draft.Document.Id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Get(draft.Document.Id));
        Assert.Equal(1, (await _w.As(Head, new GetSupervisionQuantityReportsQuery(new SupervisionDocumentFilterDto { ContractId = contract.Id }))).TotalCount);
    }

    [Fact]
    public async Task The_template_comes_back_filled()
    {
        var (contract, first, second) = await Running();
        await _w.Measured(contract.Id, Day(-80), Day(-50), (first, 70));
        var report = await _w.AddQuantities(QuantityForm(contract.Id, Day(-50), Day(-10), (second, 4)));
        Assert.Equal(2, (await Get(report.Document.Id, allItems: true)).Lines.Count);
        var file = await _w.As(Head, new GetSupervisionQuantityTemplateQuery(report.Document.Id));
        Assert.Equal($"{report.Document.Number}.xlsx", file.FileName);
        using var stream = new MemoryStream();
        await using (file.Content) await file.Content.CopyToAsync(stream);
        using var book = new XLWorkbook(stream);
        var sheet = book.Worksheet("الكميات");
        Assert.Contains("كميات الفترة وحدها", sheet.Cell(1, 1).GetString(), StringComparison.Ordinal);
        Assert.Equal(("1.1", "", 100d, 70d), (sheet.Cell(4, 1).GetString(), sheet.Cell(4, 5).GetString(), sheet.Cell(4, 9).GetDouble(), sheet.Cell(4, 10).GetDouble()));
        Assert.Equal(("1.2", 4d), (sheet.Cell(5, 1).GetString(), sheet.Cell(5, 5).GetDouble()));

        Task<SupervisionItemsImportReportDto> Import(bool dryRun) =>
            _w.As(Head, new ImportSupervisionQuantityLinesCommand(report.Document.Id, ItemsFile.Save(book), dryRun));
        // كميات خاطئة تُذكر في المعاينة ولا يُحفظ منها شيء
        sheet.Cell(4, 5).Value = "عشرة";
        sheet.Cell(5, 4).Value = 6;
        var preview = await Import(true);
        Assert.Equal((true, 2, 1), (preview.DryRun, preview.Total, preview.Valid));
        Assert.Contains("كمية فريق الإشراف «عشرة» غير مفهومة", preview.Rows[0].Message, StringComparison.Ordinal);
        Assert.Contains("في الملف أخطاء (السطر 4)", (await Assert.ThrowsAsync<InvalidOperationException>(() => Import(false))).Message, StringComparison.Ordinal);
        sheet.Cell(4, 5).Value = 40.5;
        var saved = await Import(false);
        Assert.Equal((2, 2020m), (saved.Valid, saved.Amount));   // 40.5×40 + 4×100
        Assert.Contains("المنفَّذ 110.5 أكبر من كمية العقد 100", saved.Rows[0].Message, StringComparison.Ordinal);
        var after = await Get(report.Document.Id);
        Assert.Equal([(40.5m, null), (4m, 6m)], after.Lines.Select(l => (l.SupervisionQuantity, l.ExecutionQuantity)));
        Assert.StartsWith("استورد بنود محضر", _w.LogOf(SupervisionEntityType.Document, report.Document.Id).Last().Title, StringComparison.Ordinal);

        // كل السطور فارغة
        foreach (var cell in sheet.Range(4, 4, 5, 7).Cells()) cell.Clear();
        Assert.Contains("لا كميات في الملف", (await Assert.ThrowsAsync<InvalidOperationException>(() => Import(true))).Message, StringComparison.Ordinal);
    }

    // جدول النموذج الورقي P_04 بعناوينه، بلا معرّفات
    [Fact]
    public async Task A_paper_table_is_matched_by_code()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 40, Item("1.1", 100, 40), Item("1.2", 60, 100), Item("2", 5, 5), new() { Code = "2", Description = "بند آخر بالكود نفسه", Unit = "عدد", Quantity = 9, UnitPrice = 1 });
        var report = await _w.AddQuantities(QuantityForm(contract.Id, Day(-20), Day(-10)));
        async Task<SupervisionItemsImportReportDto> Preview(params object?[][] rows) =>
            await _w.As(Head, new ImportSupervisionQuantityLinesCommand(report.Document.Id,
                ItemsFile.Of([["رقم البند", "البند / وصف العمل", "الوحدة", "الكمية المقاسة (فريق التنفيذ)", "الكمية المرفوعة (المقاول)"], .. rows]), true));

        var preview = await Preview(["1.1", "أي وصف", "م³", 10, 12], ["1.2", null, "متر مكعب", 3], ["7.7", null, null, 1], [null, "بلا كود", null, 1],
            ["2", null, "عدد", 1], ["2", "بند آخر بالكود نفسه", "عدد", 2], ["1.1", null, null, 5]);
        Assert.Equal([true, true, false, false, false, true, false], preview.Rows.Select(r => r.Ok));
        Assert.Contains("ووحدة البند", preview.Rows[1].Message, StringComparison.Ordinal);
        Assert.Contains("البند غير موجود في العقد", preview.Rows[2].Message, StringComparison.Ordinal);
        Assert.Contains("كود البند مطلوب", preview.Rows[3].Message, StringComparison.Ordinal);
        Assert.Contains("الكود مكرر في العقد", preview.Rows[4].Message, StringComparison.Ordinal);
        Assert.Contains("البند مكرر في الملف", preview.Rows[6].Message, StringComparison.Ordinal);

        // معرّف من عقد آخر، أو لا يوافق كود سطره
        async Task<string> WithId(object code, object id) => (await _w.As(Head, new ImportSupervisionQuantityLinesCommand(report.Document.Id,
            ItemsFile.Of(["كود البند", "كمية فريق الإشراف", "معرّف البند (لا تعدّله)"], [code, 5, id]), true))).Rows[0].Message;
        Assert.Contains("لا يخص هذا العقد", await WithId("1.1", 987654), StringComparison.Ordinal);
        Assert.Contains("غير كود البند الذي يشير إليه معرّفه", await WithId("1.2", contract.Items[0].Id), StringComparison.Ordinal);
        Assert.Equal("", await WithId("1.1", contract.Items[0].Id));

        var lump = await _w.AddRunning(project.Id, 30);
        var bare = await _w.AddQuantities(QuantityForm(lump.Id, Day(-20), Day(-10)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new ImportSupervisionQuantityLinesCommand(bare.Document.Id, ItemsFile.With(["1", null, null, null, 1]), true)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new GetSupervisionQuantityTemplateQuery(bare.Document.Id)));
    }

    [Fact]
    public async Task Quantities_have_their_own_permissions()
    {
        _w.AddUser(20, Branch, "مدخل الكميات", SupervisionPermissions.ViewQuantities, SupervisionPermissions.CreateQuantityReport);
        _w.AddUser(21, Branch, "عقود فقط", SupervisionPermissions.ViewContracts, SupervisionPermissions.ViewProjects);
        var (contract, first, _) = await Running();
        var report = await _w.AddQuantities(QuantityForm(contract.Id, Day(-20), Day(-10), (first, 50)), 20);
        Assert.Equal((false, false, false), (report.Document.CanEdit, report.Document.CanDelete, report.Document.CanArchive));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Archive(report.Document.Id, 20));
        await _w.Archive(report.Document.Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(report.Document.Id, user: Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Summary(contract.Id, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.AddQuantities(QuantityForm(contract.Id, Day(-9), Day(-1)), Stranger));
        // قيمة المنفَّذ لمن يعرض الكميات وحده
        Assert.Equal((null, null), ((await _w.Contract(contract.Id, 21)).FollowUp.ProgressPercent, (await _w.Contract(contract.Id, 21)).FollowUp.ExecutedValue));
        Assert.Equal((20m, 2000m), ((await _w.Contract(contract.Id, Follower)).FollowUp.ProgressPercent, (await _w.Contract(contract.Id, Follower)).FollowUp.ExecutedValue));
    }
}
