using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Materials.Commands.Create;
using Application.Features.EngineeringSupervision.Materials.Commands.Delete;
using Application.Features.EngineeringSupervision.Materials.Commands.ImportLines;
using Application.Features.EngineeringSupervision.Materials.Commands.Update;
using Application.Features.EngineeringSupervision.Materials.Queries.GetAll;
using Application.Features.EngineeringSupervision.Materials.Queries.GetById;
using Application.Features.EngineeringSupervision.Materials.Queries.GetTemplate;
using Application.Features.EngineeringSupervision.Quantities.Commands.Delete;
using ClosedXML.Excel;
using Domain.Enums.EngineeringSupervision;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>مطابقة مواد المستودع: الفرق = المسحوب − المنفَّذ − المعاد، ومراجعها، وملف Excel</summary>
public sealed class SupervisionMaterialTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private Task<SupervisionMaterialReportDto> Get(int id, int user = Head) => _w.As(user, new GetSupervisionMaterialReportByIdQuery(id));

    private Task<SupervisionMaterialReportDto> Add(SupervisionMaterialReportFormDto form, int user = Head) => _w.As(user, new CreateSupervisionMaterialReportCommand(form));

    private static SupervisionMaterialLineFormDto Line(string material, decimal withdrawn, decimal executed, decimal returned = 0, decimal? price = null, string? action = null) =>
        new() { Material = material, Unit = "طن", WithdrawnQuantity = withdrawn, ExecutedQuantity = executed, ReturnedQuantity = returned, UnitPrice = price, ProposedAction = action };

    private static SupervisionMaterialReportFormDto Form(int contractId, params SupervisionMaterialLineFormDto[] lines) => new()
    {
        ContractId = contractId,
        Source = (int)SupervisionDocumentSource.ExecutingBranch,
        DocumentDate = Day(-1),
        WarehouseName = " مستودع المزة ",
        Lines = [.. lines]
    };

    [Fact]
    public async Task Differences_are_computed_and_explained()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 40, Item("1.1", 100, 40));
        var quantities = await _w.AddQuantities(QuantityForm(contract.Id, Day(-30), Day(-10), (contract.Items[0].Id, 5)));
        var form = Form(contract.Id, Line("حديد مبروم", 20, 18.5m, 1, 650.55m), Line("إسمنت", 100, 98, 5), Line("رمل", 10, 10, action: "لا شيء"), Line("بحص", 7, 6, action: "يُعاد"));
        form.QuantityReportId = quantities.Document.Id;
        form.WithdrawalReportNumber = "س-12";
        form.WithdrawalReportDate = Day(-5);
        var report = await Add(form);
        Assert.StartsWith($"P05-{DateTime.Now.Year % 100:D2}-", report.Document.Number, StringComparison.Ordinal);
        Assert.Equal(("مستودع المزة", 4, 3, 325.28m, quantities.Document.Number), (report.WarehouseName, report.LinesCount, report.DifferencesCount, report.DifferencesValue, report.QuantityReportNumber));
        Assert.Equal([(0.5m, 325.28m), (-3m, null), (0m, null), (1m, null)], report.Lines.Select(l => (l.DifferenceQuantity, l.DifferenceValue)));
        Assert.Equal([1, 2, 3, 4], report.Lines.Select(l => l.SortOrder));
        Assert.Equal(
        [
            "مواد فيها فرق بلا إجراء مقترح: 2 (حديد مبروم، إسمنت)",
            "مواد زاد المنفَّذ والمعاد منها على المسحوب: 1 (إسمنت)",
            $"محضر الحصر {quantities.Document.Number} لم يُؤرشف بعد (مسودة)"
        ], report.Document.Warnings);
        Assert.Equal((4, 325.28m), Assert.Single((await _w.As(Follower, new GetSupervisionMaterialReportsQuery(new SupervisionDocumentFilterDto { ProjectId = project.Id }))).Items
            .Select(r => (r.LinesCount, r.DifferencesValue))));

        // محضر حصر يستند إليه تقرير لا يُحذف
        Assert.Contains($"تقوم عليها وثائق أخرى: تقرير مطابقة المواد {report.Document.Number}", (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _w.As(Head, new DeleteSupervisionQuantityReportCommand(quantities.Document.Id)))).Message, StringComparison.Ordinal);

        // كتاب الانتهاء المؤرشف يظهر في التقرير كما في رأس النموذج
        Assert.Null(report.EndOfWorksNumber);
        var end = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.EndOfWorks, contract.Id, Day(-1)));
        await _w.Archive(end.Id);
        Assert.Equal(("ص-1", Day(-1)), ((await Get(report.Document.Id)).EndOfWorksNumber, (await Get(report.Document.Id)).EndOfWorksDate));

        // المواد كاملة بترتيبها: السطر المحفوظ يأخذ ما صار في موضعه، والغائبة = بلا تغيير
        form.Lines = [Line("إسمنت", 100, 95, 5), Line("حديد مبروم", 20, 19, 1)];
        form.QuantityReportId = null;
        var updated = await _w.As(Head, new UpdateSupervisionMaterialReportCommand(report.Document.Id, form));
        Assert.Equal([(report.Lines[0].Id, "إسمنت"), (report.Lines[1].Id, "حديد مبروم")], updated.Lines.Select(l => (l.Id, l.Material)));
        Assert.Equal((0, null, true), (updated.DifferencesCount, updated.QuantityReportId, updated.Document.Warnings.Count == 0));
        Assert.Contains("المواد: عُدّل 2، حُذف 2", _w.LogOf(SupervisionEntityType.Document, report.Document.Id).Last().Details, StringComparison.Ordinal);
        form.Lines = null;
        Assert.Equal(2, (await _w.As(Head, new UpdateSupervisionMaterialReportCommand(report.Document.Id, form))).LinesCount);
        await _w.As(Head, new DeleteSupervisionQuantityReportCommand(quantities.Document.Id));

        await _w.Archive(report.Document.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new UpdateSupervisionMaterialReportCommand(report.Document.Id, form)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionMaterialReportCommand(report.Document.Id)));
        var empty = await Add(Form(contract.Id));
        Assert.Equal("لا مواد في التقرير", Assert.Single(empty.Document.Warnings));
        await _w.As(Head, new DeleteSupervisionMaterialReportCommand(empty.Document.Id));
    }

    [Fact]
    public async Task A_report_is_checked()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        var other = await _w.AddRunning(project.Id, 20);
        var elsewhere = await _w.AddQuantities(QuantityForm(other.Id, Day(-9), Day(-1)));
        async Task Refused(string message, Action<SupervisionMaterialReportFormDto> change)
        {
            var form = Form(contract.Id, Line("حديد", 20, 18));
            change(form);
            Assert.Contains(message, (await Assert.ThrowsAnyAsync<Exception>(() => Add(form))).Message, StringComparison.Ordinal);
        }
        await Refused("محضر الحصر المذكور غير موجود على هذا العقد", f => f.QuantityReportId = elsewhere.Document.Id);
        await Refused("محضر الحصر المذكور غير موجود على هذا العقد", f => f.QuantityReportId = 9999);
        await Refused("تاريخ الاستلام لا يكون في المستقبل", f => f.ReceivedDate = Day(1));
        await Refused("تاريخ تقرير المواد المسحوبة لا يكون في المستقبل", f => f.WithdrawalReportDate = Day(1));
        await Refused("تاريخ تقرير لجنة الرقابة لا يكون في المستقبل", f => f.ControlReportDate = Day(1));
        await Refused("اسم المادة مطلوب", f => f.Lines![0].Material = " ");
        await Refused("وحدة المادة مطلوبة", f => f.Lines![0].Unit = "");
        await Refused("الكمية المنفذة رقم غير سالب", f => f.Lines![0].ExecutedQuantity = -1);
        await Refused("بثلاث منازل", f => f.Lines![0].WithdrawnQuantity = 1.0001m);
        await Refused("السعر رقم غير سالب", f => f.Lines![0].UnitPrice = 1.005m);
        await Refused("الوثائق الميدانية لعقد موقّع", f => f.ContractId = _w.AddContract(project.Id).GetAwaiter().GetResult().Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Add(Form(contract.Id), Stranger));
        var report = await Add(Form(contract.Id, Line("حديد", 20, 18)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(report.Document.Id, Stranger));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Get(elsewhere.Document.Id));   // ليس تقرير مواد
    }

    [Fact]
    public async Task The_template_comes_back_filled()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id);
        var report = await Add(Form(contract.Id));
        async Task<XLWorkbook> Template()
        {
            var file = await _w.As(Head, new GetSupervisionMaterialTemplateQuery(report.Document.Id));
            var stream = new MemoryStream();
            await using (file.Content) await file.Content.CopyToAsync(stream);
            return new XLWorkbook(stream);
        }
        Task<SupervisionItemsImportReportDto> Import(MemoryStream file, bool dryRun) =>
            _w.As(Head, new ImportSupervisionMaterialLinesCommand(report.Document.Id, file, dryRun));

        // قالب تقرير فارغ: سطر مثال بمعادلتيه لا يُستورد، ولو رُفع كما هو فلا مواد فيه
        using var empty = await Template();
        var sheet = empty.Worksheet("المواد");
        Assert.StartsWith("مثال", sheet.Cell(4, 2).GetString(), StringComparison.Ordinal);
        Assert.Equal(("D4-E4-F4", "ROUND(I4*G4,2)"), (sheet.Cell(4, 9).FormulaA1, sheet.Cell(4, 10).FormulaA1));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Import(ItemsFile.Save(empty), true));

        // أول سطر حقيقي بعد المثال، بفاصلة آلاف وأرقام عربية
        (sheet.Cell(5, 2).Value, sheet.Cell(5, 3).Value, sheet.Cell(5, 4).Value, sheet.Cell(5, 5).Value) = ("إسمنت", "طن", "١٬٢٠٠٫٥", "1,000");
        (sheet.Cell(6, 2).Value, sheet.Cell(6, 3).Value, sheet.Cell(6, 4).Value, sheet.Cell(6, 7).Value) = ("حديد", "طن", 5, "غالٍ");
        (sheet.Cell(7, 2).Value, sheet.Cell(7, 5).Value) = ("رمل", 1);
        var preview = await Import(ItemsFile.Save(empty), true);
        Assert.Equal((3, 1), (preview.Total, preview.Valid));
        Assert.Contains("فرق 200.5 بلا إجراء مقترح", preview.Rows[0].Message, StringComparison.Ordinal);
        Assert.Contains("السعر «غالٍ» غير مفهوم", preview.Rows[1].Message, StringComparison.Ordinal);
        Assert.Contains("الكمية المسحوبة مطلوبة", preview.Rows[2].Message, StringComparison.Ordinal);
        Assert.Contains("وحدة المادة مطلوبة", preview.Rows[2].Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Import(ItemsFile.Save(empty), false));
        Assert.Empty((await Get(report.Document.Id)).Lines);

        sheet.Cell(6, 7).Value = 650.5;
        sheet.Row(7).Delete();
        var saved = await Import(ItemsFile.Save(empty), false);
        Assert.Equal((2, 3252.5m), (saved.Valid, saved.Amount));   // 5 × 650.5، والأول بلا سعر
        Assert.Equal([("إسمنت", 200.5m), ("حديد", 5m)], (await Get(report.Document.Id)).Lines.Select(l => (l.Material, l.DifferenceQuantity)));

        // القالب بعد الحفظ بمواد التقرير نفسها، ويعود كما هو
        using var filled = await Template();
        Assert.Equal("إسمنت", filled.Worksheet("المواد").Cell(4, 2).GetString());
        Assert.Equal((2, 2), ((await Import(ItemsFile.Save(filled), true)).Total, (await Import(ItemsFile.Save(filled), true)).Valid));
        // وجدول النموذج الورقي بعناوينه
        var paper = await Import(ItemsFile.Of(["الكود", "بيان المادة", "الواحدة", "الكمية المسحوبة من المستودع", "المنفذة", "المرتجعة"], ["7", "بحص", "م3", 10, 7, 4]), true);
        Assert.Equal("المنفَّذ والمعاد أكبر من المسحوب بمقدار 1", Assert.Single(paper.Rows).Message);
    }
}
