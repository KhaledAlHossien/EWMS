using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Boqs;
using Application.Features.EngineeringSupervision.Boqs.Commands.Create;
using Application.Features.EngineeringSupervision.Boqs.Commands.Delete;
using Application.Features.EngineeringSupervision.Boqs.Commands.Import;
using Application.Features.EngineeringSupervision.Boqs.Queries.Export;
using Application.Features.EngineeringSupervision.Boqs.Queries.GetById;
using Application.Features.EngineeringSupervision.Boqs.Queries.GetByProject;
using Application.Features.EngineeringSupervision.Boqs.Queries.GetTemplate;
using Application.Features.EngineeringSupervision.Contracts.Queries.GetById;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Infrastructure.Files;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>جدول الكميات: نسخه، ربط العقود به، استيراده وتصديره، وإخفاء الأسعار التقديرية</summary>
public sealed class SupervisionBoqTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    [Fact]
    public async Task A_new_version_becomes_current_and_contracts_keep_theirs()
    {
        var project = await _w.Open();
        var v1 = await _w.AddBoq(project.Id, ("1", 100, 10), ("2", 50, null));
        Assert.Equal((1, true, 2, 1000m), (v1.VersionNumber, v1.IsCurrent, v1.ItemsCount, v1.EstimatedTotal));
        Assert.True(v1.CanDelete);
        var contract = await _w.AddContract(project.Id, null, Linked(v1.Items[0].Id, 60, 9));

        var v2 = await _w.AddBoq(project.Id, ("1", 120, null), ("3", 5, null));
        Assert.Null(v2.EstimatedTotal);   // بلا أي سعر تقديري: لا مجموع، لا صفر
        var versions = await _w.As(Head, new GetSupervisionBoqsQuery(project.Id));
        Assert.Equal([(2, true, false), (1, false, true)], versions.Select(v => (v.VersionNumber, v.IsCurrent, v.InUse)));
        Assert.Equal(2, (await _w.As(Head, new Application.Features.EngineeringSupervision.Projects.Queries.GetById.GetSupervisionProjectByIdQuery(project.Id))).CurrentBoqVersion);

        // عقد على V1 يُحسب في نسخته ببنده، وفي V2 بكود البند
        Assert.Equal(60, (await _w.As(Head, new GetSupervisionBoqByIdQuery(v1.Id))).Items.Single(i => i.Code == "1").ContractedQuantity);
        v2 = await _w.As(Head, new GetSupervisionBoqByIdQuery(v2.Id));
        Assert.Equal([60m, 0m], v2.Items.Select(i => i.ContractedQuantity));
        Assert.Contains((await _w.As(Head, new GetSupervisionContractByIdQuery(contract.Id))).Warnings, w => w.Contains("نسخة سابقة") && w.Contains("V2"));

        // المربوطة بعقد لا تُحذف؛ وحذف المعمول بها يعيد أحدث نسخة باقية
        Assert.Contains("V1 مربوطة ببنود عقد", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionBoqCommand(v1.Id)))).Message);
        await _w.As(Head, new DeleteSupervisionBoqCommand(v2.Id));
        Assert.True((await _w.As(Head, new GetSupervisionBoqByIdQuery(v1.Id))).IsCurrent);

        // رقم النسخة المحذوفة لا يعود إلا إن كانت الأخيرة
        Assert.Equal(2, (await _w.AddBoq(project.Id, ("1", 1, null))).VersionNumber);
    }

    [Fact]
    public void Quantities_of_another_version_are_matched_by_a_unique_code()
    {
        (int, string)[] items = [(1, "A"), (2, "B"), (3, "B")];
        SupervisionContractedRow[] rows =
        [
            new(ContractId: 1, BoqId: 9, BoqItemId: 1, Code: "A", Quantity: 5),
            new(ContractId: 2, BoqId: 8, BoqItemId: 70, Code: "a", Quantity: 7),
            new(ContractId: 2, BoqId: 8, BoqItemId: 71, Code: "B", Quantity: 100),   // الكود مكرر هنا: لا يُنسب إلى أيّهما
            new(ContractId: 3, BoqId: 9, BoqItemId: 3, Code: "B", Quantity: 2)
        ];
        Assert.Equal([(1, 12m), (2, 0m), (3, 2m)], SupervisionBoqRules.Contracted(9, items, rows).Select(p => (p.Key, p.Value)));
        Assert.Equal(7, SupervisionBoqRules.Contracted(9, items, rows, exceptContractId: 1)[1]);
    }

    [Fact]
    public async Task Estimated_prices_are_shown_to_their_permission_only()
    {
        _w.AddUser(20, Branch, "بلا أسعار", SupervisionPermissions.ViewProjects, SupervisionPermissions.ViewBoqs, SupervisionPermissions.ExportBoq, SupervisionPermissions.ImportBoq);
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1", 100, 10));

        var hidden = await _w.As(20, new GetSupervisionBoqByIdQuery(boq.Id));
        Assert.True(hidden.PricesHidden);
        Assert.Equal((null, null, null), (hidden.EstimatedTotal, hidden.Items[0].EstimatedUnitPrice, hidden.Items[0].EstimatedTotal));
        var listed = Assert.Single(await _w.As(20, new GetSupervisionBoqsQuery(project.Id)));
        Assert.Equal((true, null), (listed.PricesHidden, listed.EstimatedTotal));
        Assert.Equal(1000, (await _w.As(Head, new GetSupervisionBoqByIdQuery(boq.Id))).Items[0].EstimatedTotal);

        // ولا في الملف المصدَّر ولا في مجموع معاينة الاستيراد
        var sheets = new SupervisionItemsSpreadsheet();
        Assert.Equal("", sheets.Read((await _w.As(20, new ExportSupervisionBoqQuery(boq.Id, false))).Content, 10)[0].UnitPrice);
        Assert.Equal("10", sheets.Read((await _w.As(Head, new ExportSupervisionBoqQuery(boq.Id, false))).Content, 10)[0].UnitPrice);
        Assert.Equal("", sheets.Read((await _w.As(Head, new ExportSupervisionBoqQuery(boq.Id, true))).Content, 10)[0].UnitPrice);
        Assert.Null((await _w.As(20, new ImportSupervisionBoqCommand(project.Id, 1, ItemsFile.With(["1", null, "بند", "م", 2, 5]), "a.xlsx", true))).Amount);

        // كل تصدير في سجل التقارير
        Assert.Equal(["supervision-boq", "supervision-boq", "supervision-boq"], _w.Read(db => db.ReportExportLogs.Select(l => l.ReportKey).ToList()));
    }

    [Fact]
    public async Task An_import_is_previewed_then_saved_whole()
    {
        var project = await _w.Open();
        MemoryStream File() => ItemsFile.With(
            ["1.1", "مدني", "حفريات", "م3", "١٬٢٠٠٫٥", 2],
            ["1.1", "مدني", "حفريات صخرية", "م3", 10.12345, null],
            ["2", null, "ردم", "م3", 0, 1]);

        var preview = await _w.As(Head, new ImportSupervisionBoqCommand(project.Id, 1, File(), "كميات.xlsx", DryRun: true));
        Assert.Equal((true, 3, 3, 2401m, null), (preview.DryRun, preview.Total, preview.Valid, preview.Amount, preview.BoqId));
        Assert.Equal(["الكود مكرر في الملف", "الكمية: قُرّب الرقم إلى 10.123 — الكود مكرر في الملف", "الكمية صفر"], preview.Rows.Select(r => r.Message));
        Assert.Empty(await _w.As(Head, new GetSupervisionBoqsQuery(project.Id)));

        var saved = await _w.As(Head, new ImportSupervisionBoqCommand(project.Id, 2, File(), @"C:\ملفات\كميات.xlsx", DryRun: false));
        Assert.Equal(1, saved.VersionNumber);
        var boq = await _w.As(Head, new GetSupervisionBoqByIdQuery(saved.BoqId!.Value));
        Assert.Equal(("كميات.xlsx", "ليرة سورية", 2401m), (boq.SourceFileName, boq.CurrencyName, boq.EstimatedTotal));
        Assert.Equal([1200.5m, 10.123m, 0m], boq.Items.Select(i => i.Quantity));
        Assert.Equal([1, 2, 3], boq.Items.Select(i => i.SortOrder));
        Assert.Equal(SupervisionLogAction.Imported, Assert.Single(_w.LogOf(SupervisionEntityType.Boq, boq.Id)).Action);
    }

    [Fact]
    public async Task A_file_with_one_wrong_row_saves_nothing()
    {
        var project = await _w.Open();
        MemoryStream File() => ItemsFile.With(["1", null, "حفريات", "م3", 5, null], ["2", null, "", null, "12,5", -1]);
        var preview = await _w.As(Head, new ImportSupervisionBoqCommand(project.Id, 1, File(), "a.xlsx", DryRun: true));
        Assert.Equal((2, 1), (preview.Total, preview.Valid));
        var bad = preview.Rows.Single(r => !r.Ok);
        Assert.Equal(3, bad.Row);
        foreach (var text in new[] { "«12,5» غير مفهومة", "وصف البند مطلوب", "وحدة البند مطلوبة", "السعر رقم غير سالب" }) Assert.Contains(text, bad.Message);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new ImportSupervisionBoqCommand(project.Id, 1, File(), "a.xlsx", DryRun: false)));
        Assert.Contains("لم يُحفظ شيء: في الملف أخطاء (السطر 3)", error.Message);
        Assert.Empty(await _w.As(Head, new GetSupervisionBoqsQuery(project.Id)));
    }

    [Fact]
    public async Task Typed_items_are_checked_with_their_place()
    {
        var project = await _w.Open();
        var error = await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new CreateSupervisionBoqCommand(project.Id, new SupervisionBoqFormDto
        {
            Currency = 1,
            Items = [new() { Code = "1", Description = "بند", Unit = "م", Quantity = 1 }, new() { Code = "2", Description = "بند", Unit = "", Quantity = 1.23456m }]
        })));
        Assert.Contains(error.Errors, e => e.ErrorMessage == "البند 2: وحدة البند مطلوبة");
        Assert.Contains(error.Errors, e => e.ErrorMessage == "البند 2: الكمية بثلاث منازل عشرية على الأكثر");
        await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new CreateSupervisionBoqCommand(project.Id, new SupervisionBoqFormDto { Currency = 1, Items = [] })));
    }

    [Fact]
    public async Task A_closed_project_or_another_branch_adds_no_version()
    {
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1", 1, null));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionBoqByIdQuery(boq.Id)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionBoqsQuery(project.Id)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new ExportSupervisionBoqQuery(boq.Id, true)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new ImportSupervisionBoqCommand(project.Id, 1, ItemsFile.With(["1", null, "أ", "م", 1]), "a.xlsx", true)));

        await _w.AddFinished(project.Id);
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = 3 }));
        Assert.Contains("المشروع مكتمل", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.AddBoq(project.Id, ("1", 1, null)))).Message);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionBoqCommand(boq.Id)));
        Assert.False((await _w.As(Head, new GetSupervisionBoqByIdQuery(boq.Id))).CanDelete);
        Assert.True((await _w.As(Head, new GetSupervisionItemsTemplateQuery())).Content.Length > 0);
    }

    private static SupervisionContractItemFormDto Linked(int boqItemId, decimal quantity, decimal price) => new() { BoqItemId = boqItemId, Quantity = quantity, UnitPrice = price };
}
