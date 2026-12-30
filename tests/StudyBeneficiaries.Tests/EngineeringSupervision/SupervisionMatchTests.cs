using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts.Commands.ReturnToPreparation;
using Application.Features.EngineeringSupervision.Contracts.Commands.Update;
using Application.Features.EngineeringSupervision.Materials.Commands.Create;
using Application.Features.EngineeringSupervision.Materials.Commands.Update;
using Application.Features.EngineeringSupervision.PriceMatches.Commands.Create;
using Application.Features.EngineeringSupervision.PriceMatches.Commands.Delete;
using Application.Features.EngineeringSupervision.PriceMatches.Commands.ImportLines;
using Application.Features.EngineeringSupervision.PriceMatches.Commands.Update;
using Application.Features.EngineeringSupervision.PriceMatches.Queries.GetAll;
using Application.Features.EngineeringSupervision.PriceMatches.Queries.GetById;
using Application.Features.EngineeringSupervision.PriceMatches.Queries.GetTemplate;
using Application.Features.EngineeringSupervision.Quantities.Commands.ImportLines;
using Application.Features.EngineeringSupervision.Quantities.Commands.Update;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetById;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetTemplate;
using ClosedXML.Excel;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Kind = Domain.Enums.EngineeringSupervision.SupervisionDocumentKind;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>ما يسبق محضر الاستلام: الحصر الفعلي للمساحة، ثم مطابقة الكشوف بالكميات المعتمدة، ومطابقة المواد</summary>
public sealed class SupervisionMatchTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionMatchTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    private async Task Refused<TException>(string message, Func<Task> run) where TException : Exception =>
        Assert.Contains(message, (await Assert.ThrowsAsync<TException>(run)).Message, StringComparison.Ordinal);

    /// <summary>عقد قيمته 10,000 انتهت أعماله: 100 × 40 و60 × 100، وقاس الإشراف 90 و50</summary>
    private async Task<(SupervisionContractDto Contract, int First, int Second, int Report)> Ended()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id, 80, Item("1.1", 100, 40), Item("1.2", 60, 100));
        var (first, second) = (contract.Items[0].Id, contract.Items[1].Id);
        var report = await _w.Measured(contract.Id, Day(-80), Day(-30), (first, 90), (second, 50));
        await _w.EndWorks(contract.ProjectId, contract.Id, 20);
        return (await _w.Contract(contract.Id), first, second, report.Document.Id);
    }

    private static SupervisionQuantityReportFormDto SurveyForm(int contractId, params (int ItemId, decimal? Quantity)[] lines) => new()
    {
        Kind = (int)Kind.QuantitySurvey,
        ContractId = contractId,
        Source = (int)SupervisionDocumentSource.ExecutingBranch,
        DocumentDate = Day(-5),
        PeriodFrom = Day(-8),
        PeriodTo = Day(-5),
        Members = [.. BothMembers],
        Lines = lines.Select(l => new SupervisionQuantityLineFormDto { ContractItemId = l.ItemId, SurveyQuantity = l.Quantity }).ToList()
    };

    private static SupervisionPriceMatchFormDto MatchForm(int contractId, params (int ItemId, decimal? Quantity)[] lines) => new()
    {
        ContractId = contractId,
        DocumentDate = DateTime.Today,
        StatementsCount = 3,
        FinalStatementNumber = "ك-3",
        FinalStatementDate = Day(-10),
        Lines = lines.Select(l => new SupervisionPriceMatchLineFormDto { ContractItemId = l.ItemId, StatementsQuantity = l.Quantity }).ToList()
    };

    private Task<SupervisionPriceMatchDto> Add(SupervisionPriceMatchFormDto form, int user = Head) => _w.As(user, new CreateSupervisionPriceMatchCommand(form));

    private Task<SupervisionPriceMatchDto> Get(int id, bool allItems = false, int user = Head) => _w.As(user, new GetSupervisionPriceMatchByIdQuery(id, allItems));

    // ════════════════════ الحصر الفعلي ════════════════════

    [Fact]
    public async Task What_the_survey_team_measured_is_the_approved_quantity()
    {
        var (contract, first, second, _) = await Ended();
        var form = SurveyForm(contract.Id, (first, 85));
        (form.IsFinal, form.IsCumulative, form.StageNumber) = (false, false, 4);
        form.Lines![0].SupervisionQuantity = 999;   // ليس من أعمدة الحصر الفعلي
        var survey = await _w.AddQuantities(form);
        Assert.Matches(@"^PC0302-\d\d-0001$", survey.Document.Number);
        Assert.Equal((true, true, null, "من الإدارة"), (survey.IsFinal, survey.IsCumulative, survey.StageNumber, survey.Document.SourceName));
        Assert.Equal((85m, null, 85m, 90m, 85m), (survey.Lines[0].SurveyQuantity, survey.Lines[0].SupervisionQuantity, survey.Lines[0].MeasuredQuantity, survey.Lines[0].PreviousQuantity, survey.Lines[0].TotalQuantity));
        Assert.Contains("بنود من العقد لم تُقَس في الحصر الفعلي: 1", survey.Document.Warnings);
        Assert.Contains("بنود قاسها فريق المساحة أقل مما في محاضر الحصر السابقة: 1 (1.1)", survey.Document.Warnings);
        Assert.Equal(84m, survey.MeasuredPercent);   // 85×40 + 50×100: البند غير المقيس على آخر محضر

        await Refused<ValidationException>("اكتب كمية واحدة على الأقل", () => _w.AddQuantities(SurveyForm(contract.Id, (first, null))));
        await Refused<InvalidOperationException>("اكتب ما قاسه فريق المساحة", () =>
        {
            var other = SurveyForm(contract.Id);
            other.Lines = [new() { ContractItemId = first, SupervisionQuantity = 5 }];
            return _w.AddQuantities(other);
        });
        await Refused<InvalidOperationException>("أضف أعضاء اللجنة", () =>
        {
            var bare = SurveyForm(contract.Id, (first, 1));
            bare.Members = null;
            return _w.AddQuantities(bare);
        });

        // لا يدخل في المتراكم قبل توقيعه، ويؤرشفه آخر توقيع
        var sent = await _w.Submit(survey.Document.Id);
        Assert.Equal(["رئيس اللجنة", "عضو اللجنة", "المساحة والكميات", "رئيس الفرع"], sent.Signatures.Select(s => s.Capacity));
        Assert.Equal(86m, (await _w.Contract(contract.Id)).FollowUp.MeasuredPercent);
        Assert.Equal("مؤرشفة", (await _w.SignAll(sent.Id)).StatusName);
        var followed = (await _w.Contract(contract.Id)).FollowUp;
        Assert.Equal((84m, 8400m), (followed.MeasuredPercent, followed.ExecutedValue));
        Assert.DoesNotContain(_w.NotesOf(Follower), n => n.Type == NotificationType.SupervisionQuantitiesConsumed && n.CreatedAt > survey.Document.CreatedAt);
        // نوعه لا يتغير، وكمية المساحة ليست لمحضر عادي
        await Refused<InvalidOperationException>("كمية فريق المساحة للحصر الفعلي وحده", () =>
        {
            var plain = QuantityForm(contract.Id, Day(-9), Day(-7));
            plain.Lines = [new() { ContractItemId = first, SurveyQuantity = 5 }];
            return _w.AddQuantities(plain);
        });
        await _w.ToDraft(sent.Id);
        Assert.Equal(86m, (await _w.Contract(contract.Id)).FollowUp.MeasuredPercent);
        var empty = SurveyForm(contract.Id);
        empty.Lines = [new() { ContractItemId = second, ContractorQuantity = 60 }];
        await _w.As(Head, new UpdateSupervisionQuantityReportCommand(sent.Id, empty));
        await Refused<InvalidOperationException>("لم تُكتب كمية المساحة لأي بند", () => _w.Submit(sent.Id));
    }

    [Fact]
    public async Task The_survey_is_filled_from_its_template()
    {
        var (contract, first, _, _) = await Ended();
        var survey = await _w.AddQuantities(SurveyForm(contract.Id, (first, 80)));
        var file = await _w.As(Head, new GetSupervisionQuantityTemplateQuery(survey.Document.Id));
        using var stream = new MemoryStream();
        await using (file.Content) await file.Content.CopyToAsync(stream);
        using var book = new XLWorkbook(stream);
        var sheet = book.Worksheets.First();
        var column = sheet.Row(3).CellsUsed().Single(c => c.GetString().Contains("المساحة", StringComparison.Ordinal)).Address.ColumnNumber;
        Assert.Equal(80d, sheet.Cell(4, column).GetDouble());
        sheet.Cell(4, column).Value = 88.125;
        sheet.Cell(5, column).Value = 51;
        var saved = await _w.As(Head, new ImportSupervisionQuantityLinesCommand(survey.Document.Id, ItemsFile.Save(book), false));
        Assert.Equal((2, 8625m), (saved.Valid, saved.Amount));   // 88.125×40 + 51×100
        Assert.Equal([88.125m, 51m], (await _w.As(Head, new GetSupervisionQuantityReportByIdQuery(survey.Document.Id, false))).Lines.Select(l => l.SurveyQuantity!.Value));
    }

    // ════════════════════ مطابقة الكشوف ════════════════════

    [Fact]
    public async Task The_statements_are_compared_with_the_approved_quantities()
    {
        var (contract, first, second, report) = await Ended();
        var match = await Add(MatchForm(contract.Id, (first, 100)));
        Assert.Matches(@"^PC0401-\d\d-0001$", match.Document.Number);
        Assert.Equal((report, Day(-30), true, 3, "ك-3"), (match.QuantityReportId, match.MeasuredTo, match.QuantityReportArchived, match.StatementsCount, match.FinalStatementNumber));
        // بند نُفّذ ولم يرد في الكشوف يظهر بصفر: حق للمقاول
        Assert.Equal([(100m, 90m, -10m, -400m), (0m, 50m, 50m, 5000m)], match.Lines.Select(l => (l.StatementsQuantity, l.ApprovedQuantity, l.Difference, l.DifferenceValue)));
        Assert.Equal((8600m, 4000m, 400m, 5000m, 4600m, 2, 2), (match.ApprovedTotal, match.StatementsTotal, match.ToDeduct, match.ToAdd, match.Net, match.LinesCount, match.DifferencesCount));
        Assert.Equal("بنود نُفّذت ولم ترد في الكشوف: 1 (1.2)", Assert.Single(match.Document.Warnings));

        // حصر فعلي بعده هو المعتمد افتراضاً لما يُنشأ بعده، وتُنبَّه المسودة القديمة
        var survey = await _w.AddQuantities(SurveyForm(contract.Id, (first, 85), (second, 48)));
        await _w.Approve(survey.Document.Id);
        Assert.Contains(match.Document.Number, (await Add(MatchForm(contract.Id, (first, 85)))).Document.Warnings.Single(w => w.StartsWith("للعقد مطابقة كشوف أخرى", StringComparison.Ordinal)), StringComparison.Ordinal);
        Assert.Contains($"للعقد تقرير كميات أحدث: محضر الحصر الفعلي للكميات {survey.Document.Number}", (await Get(match.Document.Id)).Document.Warnings);
        Assert.Equal(90m, (await Get(match.Document.Id)).Lines[0].ApprovedQuantity);   // تقريرها المختار حتى تاريخه
        var form = MatchForm(contract.Id, (first, 100), (second, 48.5m));
        form.QuantityReportId = survey.Document.Id;
        form.Lines![1].Note = " يُراجع ";
        var updated = await _w.As(Head, new UpdateSupervisionPriceMatchCommand(match.Document.Id, form));
        Assert.Equal([(85m, -600m, null), (48m, -50m, "يُراجع")], updated.Lines.Select(l => (l.ApprovedQuantity, l.DifferenceValue, l.Note)));
        Assert.Equal((650m, 0m, -650m), (updated.ToDeduct, updated.ToAdd, updated.Net));
        var log = _w.LogOf(SupervisionEntityType.Document, match.Document.Id).Last().Details!;
        Assert.Contains("تقرير الكميات المعتمد", log, StringComparison.Ordinal);
        Assert.Contains("كميات الكشوف", log, StringComparison.Ordinal);

        // ترسل بأرقامها وقت الإرسال، ثم تثبت ولو تغيّر المعتمد
        await Refused<InvalidOperationException>("ليس من محاضر الحصر المؤرشفة", () => { form.QuantityReportId = match.Document.Id; return _w.As(Head, new UpdateSupervisionPriceMatchCommand(match.Document.Id, form)); });
        var sent = await _w.Submit(match.Document.Id);
        Assert.Equal(["التسعير والمقاييس", "رئيس الفرع"], sent.Signatures.Select(s => s.Capacity));
        await Refused<InvalidOperationException>("بُني عليها مطابقة", () => _w.ToDraft(survey.Document.Id));
        _w.Change(db => db.SupervisionQuantityLines.Single(l => l.ReportId == survey.Document.Id && l.ContractItemId == first).SurveyQuantity = 10);
        Assert.Equal(85m, (await Get(match.Document.Id)).Lines[0].ApprovedQuantity);
        Assert.Equal("مؤرشفة", (await _w.SignAll(match.Document.Id)).StatusName);
        var all = await Get(match.Document.Id, allItems: true);
        Assert.Equal((2, 85m), (all.Lines.Count, all.Lines[0].ApprovedQuantity));

        var listed = (await _w.As(Follower, new GetSupervisionPriceMatchesQuery(new SupervisionDocumentFilterDto { ContractId = contract.Id, Status = (int)SupervisionDocumentStatus.Archived }))).Items;
        Assert.Equal((650m, 0m, -650m, 2, 2), Assert.Single(listed) is var one ? (one.ToDeduct, one.ToAdd, one.Net, one.LinesCount, one.DifferencesCount) : default);
    }

    [Fact]
    public async Task What_can_not_be_matched_is_refused()
    {
        var project = await _w.Open();
        var lump = await _w.AddEnded(project.Id, 80, 20);
        await Refused<InvalidOperationException>("لا تقرير كميات مؤرشف لهذا العقد", () => Add(MatchForm(lump.Id)));
        var percentOnly = QuantityForm(lump.Id, Day(-80), Day(-30));
        percentOnly.ProgressPercent = 90;
        await _w.Archive((await _w.AddQuantities(percentOnly)).Document.Id);
        await Refused<InvalidOperationException>("العقد بلا بنود", () => Add(MatchForm(lump.Id)));

        var contract = await _w.AddRunning(project.Id, 80, Item("1.1", 100, 40));
        var item = contract.Items[0].Id;
        await _w.Measured(contract.Id, Day(-80), Day(-30), (item, 90));
        await Refused<InvalidOperationException>("لم تنتهِ أعمال العقد", () => Add(MatchForm(contract.Id, (item, 5))));
        await _w.EndWorks(project.Id, contract.Id, 20);
        await Refused<KeyNotFoundException>("بند غير موجود في هذا العقد", () => Add(MatchForm(contract.Id, (999, 5))));
        await Refused<InvalidOperationException>("بند مكرر في المطابقة", () => Add(MatchForm(contract.Id, (item, 5), (item, 6))));
        await Refused<ValidationException>("البند 1", () => Add(MatchForm(contract.Id, (item, -1))));
        var future = MatchForm(contract.Id, (item, 5));
        future.FinalStatementDate = Day(1);
        await Refused<ValidationException>("لا يكون في المستقبل", () => Add(future));

        // ملاحظة مفتوحة على العقد تمنع إرسالها لا كتابتها
        var match = await Add(MatchForm(contract.Id, (item, 95)));
        await _w.Visited(contract.Id, Day(-2), [Finding("تسرّب")]);
        Assert.Contains("قبل المطابقة المالية", (await Get(match.Document.Id)).Document.SubmitBlockedReason, StringComparison.Ordinal);
        await Refused<InvalidOperationException>("ملاحظات مفتوحة (1)", () => _w.Submit(match.Document.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(match.Document.Id, user: Stranger));
        await _w.As(Head, new DeleteSupervisionPriceMatchCommand(match.Document.Id));
        Assert.Equal(0, _w.Read(db => db.SupervisionPriceMatchLines.Count()));
    }

    [Fact]
    public async Task The_statements_are_read_from_Excel()
    {
        var (contract, first, second, _) = await Ended();
        var match = await Add(MatchForm(contract.Id));
        Assert.Equal((2, 0m), (match.Lines.Count, match.StatementsTotal));
        var file = await _w.As(Head, new GetSupervisionPriceMatchTemplateQuery(match.Document.Id));
        using var stream = new MemoryStream();
        await using (file.Content) await file.Content.CopyToAsync(stream);
        using var book = new XLWorkbook(stream);
        var sheet = book.Worksheet("المطابقة");
        Assert.Equal(("1.1", "", (double)first, 90d, 40d), (sheet.Cell(4, 1).GetString(), sheet.Cell(4, 4).GetString(), sheet.Cell(4, 6).GetDouble(), sheet.Cell(4, 7).GetDouble(), sheet.Cell(4, 8).GetDouble()));
        Task<SupervisionItemsImportReportDto> Import(bool dryRun) => _w.As(Head, new ImportSupervisionPriceMatchLinesCommand(match.Document.Id, ItemsFile.Save(book), dryRun));
        await Refused<InvalidOperationException>("لا كميات في الملف", () => Import(true));

        sheet.Cell(4, 4).Value = 100;
        sheet.Cell(5, 4).Value = "ألف";
        var preview = await Import(true);
        Assert.Equal((2, 1, 4000m), (preview.Total, preview.Valid, preview.Amount));
        Assert.Equal("المعتمد ميدانياً 90 — يُحسم 10", preview.Rows[0].Message);
        Assert.Contains("كمية الكشوف «ألف» غير مفهومة", preview.Rows[1].Message, StringComparison.Ordinal);
        await Refused<InvalidOperationException>("في الملف أخطاء", () => Import(false));
        Assert.Equal(0m, (await Get(match.Document.Id)).StatementsTotal);
        sheet.Cell(5, 4).Value = 50;
        await Import(false);
        var saved = await Get(match.Document.Id);
        Assert.Equal([(first, 100m, -10m), (second, 50m, 0m)], saved.Lines.Select(l => (l.ContractItemId, l.StatementsQuantity, l.Difference)));
        Assert.StartsWith("استورد كميات الكشوف إلى مطابقة", _w.LogOf(SupervisionEntityType.Document, match.Document.Id).Last().Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Items_named_in_a_match_stay_in_the_contract()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 80, Item("1.1", 100, 40), Item("1.2", 60, 100));
        var report = await _w.Measured(contract.Id, Day(-80), Day(-30), (contract.Items[0].Id, 90));
        var end = await _w.EndWorks(project.Id, contract.Id, 20);
        await Add(MatchForm(contract.Id, (contract.Items[1].Id, 5)));

        // مطابقة لم تُرسل لا تمنع التراجع حتى إعداد العقد، ثم يُحمى بندها من الحذف
        await _w.ToDraft(end.Id);
        await _w.ToDraft(report.Document.Id);
        await _w.ToDraft(_w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == Kind.Commencement).Id));
        var back = await _w.As(Head, new ReturnSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "بند زائد" }));
        var form = ContractForm(project.Id, back.ContractorId, null, [.. back.Items.Take(1).Select(i => new SupervisionContractItemFormDto { Id = i.Id, Code = i.Code, Description = i.Description, Unit = i.Unit, Quantity = i.Quantity, UnitPrice = i.UnitPrice })]);
        form.Number = back.Number;
        await Refused<InvalidOperationException>("بنود مذكورة في وثائق العقد (زيارات أو محاضر حصر أو مطابقات أو أوامر تغيير): 1.2", () => _w.As(Head, new UpdateSupervisionContractCommand(contract.Id, form)));
    }

    // ════════════════════ مطابقة المواد ════════════════════

    [Fact]
    public async Task The_materials_of_the_acceptance_are_signed_in_the_system()
    {
        var (contract, _, _, report) = await Ended();
        var form = new SupervisionMaterialReportFormDto
        {
            Kind = (int)Kind.MaterialMatch, ContractId = contract.Id, Source = (int)SupervisionDocumentSource.ExecutingBranch, DocumentDate = DateTime.Today, QuantityReportId = report,
            Lines = [new() { Material = "إسمنت", Unit = "طن", WithdrawnQuantity = 10, ExecutedQuantity = 8, ReturnedQuantity = 1, UnitPrice = 120, ProposedAction = "يُحسم" }]
        };
        var match = await _w.As(Head, new CreateSupervisionMaterialReportCommand(form));
        Assert.Matches(@"^PC0402-\d\d-0001$", match.Document.Number);
        Assert.Equal(("من الإدارة", "ص-1", Day(-20), 1m, 120m), (match.Document.SourceName, match.EndOfWorksNumber, match.EndOfWorksDate, match.Lines[0].DifferenceQuantity, match.Lines[0].DifferenceValue));

        // بلا مواد: يُكتب في الملخص أن المقاول لم يسحب شيئاً
        form.Lines = [];
        await _w.As(Head, new UpdateSupervisionMaterialReportCommand(match.Document.Id, form));
        await Refused<InvalidOperationException>("المطابقة بلا مواد", () => _w.Submit(match.Document.Id));
        form.Summary = "لم يسحب المقاول مواد من المستودع";
        await _w.As(Head, new UpdateSupervisionMaterialReportCommand(match.Document.Id, form));
        var sent = await _w.Submit(match.Document.Id);
        Assert.Equal(["التسعير والمقاييس", "رئيس الفرع"], sent.Signatures.Select(s => s.Capacity));
        Assert.Equal("مؤرشفة", (await _w.SignAll(sent.Id)).StatusName);
    }
}
