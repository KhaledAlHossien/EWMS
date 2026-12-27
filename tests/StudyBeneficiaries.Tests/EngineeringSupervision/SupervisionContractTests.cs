using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contractors.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Contracts.Commands.Cancel;
using Application.Features.EngineeringSupervision.Contracts.Commands.Certify;
using Application.Features.EngineeringSupervision.Contracts.Commands.Create;
using Application.Features.EngineeringSupervision.Contracts.Commands.Delete;
using Application.Features.EngineeringSupervision.Contracts.Commands.ImportItems;
using Application.Features.EngineeringSupervision.Contracts.Commands.ReturnToPreparation;
using Application.Features.EngineeringSupervision.Contracts.Commands.Sign;
using Application.Features.EngineeringSupervision.Contracts.Commands.Terminate;
using Application.Features.EngineeringSupervision.Contracts.Commands.Update;
using Application.Features.EngineeringSupervision.Contracts.Queries.GetAll;
using Application.Features.EngineeringSupervision.Contracts.Queries.GetById;
using Application.Features.EngineeringSupervision.Settings.Commands.Update;
using Application.Features.EngineeringSupervision.Settings.Queries.Get;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>العقود: عدة عقود للمشروع، شروطها، بنودها المربوطة بجدول الكميات، ومراحلها حتى التصديق</summary>
public sealed class SupervisionContractTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static SupervisionContractItemFormDto Linked(int boqItemId, decimal quantity, decimal price, int? id = null) =>
        new() { Id = id, BoqItemId = boqItemId, Quantity = quantity, UnitPrice = price };

    private static SupervisionContractItemFormDto Own(string code, decimal quantity, decimal price, int? id = null) =>
        new() { Id = id, Code = code, Description = $"وصف {code}", Unit = "عدد", Quantity = quantity, UnitPrice = price };

    private Task<SupervisionContractDto> Get(int id, int user = Head) => _w.As(user, new GetSupervisionContractByIdQuery(id));

    // قرار المستخدم 2026-12-26: للمشروع الواحد عدة عقود، لا عقد واحد
    [Fact]
    public async Task A_project_has_several_contracts_each_with_its_own_terms()
    {
        var project = await _w.Open();
        var first = await _w.AddContract(project.Id);
        Assert.Equal((1m, 20m, 10m, 15m, 25m, 12), (first.Terms.DailyPenaltyPercent, first.Terms.PenaltyCapPercent, first.Terms.FinalGuaranteePercent,
            first.Terms.RetentionPercent, first.Terms.ChangeLimitPercent, first.Terms.WarrantyMonths));

        // تغيير إعدادات الفرع للعقود الجديدة فقط
        var settings = await _w.As(Head, new GetSupervisionSettingsQuery(null));
        settings.Terms.FinalGuaranteePercent = 5;
        await _w.As(Head, new UpdateSupervisionSettingsCommand(new SupervisionSettingsFormDto
        {
            Terms = settings.Terms,
            StaleProjectDays = 30,
            VisitEntryDays = 3,
            GuaranteeFirstAlertDays = 30,
            GuaranteeSecondAlertDays = 15
        }));
        var second = await _w.AddContract(project.Id);
        Assert.Equal(5, second.Terms.FinalGuaranteePercent);
        Assert.Equal((10m, 1000m), ((await Get(first.Id)).Terms.FinalGuaranteePercent, (await Get(first.Id)).FinalGuaranteeRequired));

        // وللعقد شروط خاصة إن كُتبت
        var form = ContractForm(project.Id, (await _w.AddContractor()).Id);
        form.Terms = new SupervisionTermsDto { DailyPenaltyPercent = 0.5m, PenaltyCapPercent = 10, FinalGuaranteePercent = 7.5m, RetentionPercent = 5, ChangeLimitPercent = 20, WarrantyMonths = 24 };
        var third = await _w.As(Head, new CreateSupervisionContractCommand(form));
        Assert.Equal((0.5m, 750m), (third.Terms.DailyPenaltyPercent, third.FinalGuaranteeRequired));

        var list = await _w.As(Head, new GetSupervisionContractsQuery(new SupervisionContractFilterDto { ProjectId = project.Id }));
        Assert.Equal(3, list.TotalCount);
        var seen = await _w.As(Head, new Application.Features.EngineeringSupervision.Projects.Queries.GetById.GetSupervisionProjectByIdQuery(project.Id));
        Assert.Equal((3, 3), (seen.ContractsCount, seen.OpenContractsCount));
    }

    [Fact]
    public async Task Linked_items_take_their_text_from_the_boq_and_the_value_follows_the_items()
    {
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1", 100, 10), ("2", 50, 20));
        var linked = Linked(boq.Items[0].Id, 40, 9.999m);
        linked.Code = "مزوّر";
        Assert.Contains((await Assert.ThrowsAsync<ValidationException>(() => _w.AddContract(project.Id, null, linked))).Errors, e => e.ErrorMessage.Contains("السعر بمنزلتين"));

        linked.UnitPrice = 9.99m;
        var contract = await _w.AddContract(project.Id, null, linked, Own("خ-1", 3, 100));
        Assert.Equal(("1", "وصف 1", "م3", 399.6m, 100m), (contract.Items[0].Code, contract.Items[0].Description, contract.Items[0].Unit, contract.Items[0].Total, contract.Items[0].BoqQuantity));
        Assert.Equal((699.6m, 699.6m), (contract.Value, contract.ItemsTotal));
        Assert.Null(contract.Items[1].BoqItemId);

        // البند مرة واحدة في العقد، ومن جدول هذا المشروع، ومن النسخة المعمول بها
        Assert.Contains("مكرر", (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _w.AddContract(project.Id, null, Linked(boq.Items[0].Id, 1, 1), Linked(boq.Items[0].Id, 2, 1)))).Message);
        var other = await _w.Open(ProjectForm("E-2"));
        Assert.Contains("غير موجود في جدول كميات هذا المشروع", (await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.AddContract(other.Id, null, Linked(boq.Items[0].Id, 1, 1)))).Message);
        await _w.AddBoq(project.Id, ("1", 100, 10));
        Assert.Contains("من النسخة V1", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.AddContract(project.Id, null, Linked(boq.Items[1].Id, 1, 1)))).Message);

        // بلا بنود ولا قيمة: لا عقد
        Assert.Contains((await Assert.ThrowsAsync<ValidationException>(() => _w.AddContract(project.Id, null))).Errors, e => e.ErrorMessage.Contains("اكتب قيمة العقد أو أضف بنوده"));
    }

    [Fact]
    public async Task An_edit_keeps_the_items_it_was_given_and_replaces_a_changed_link()
    {
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1", 100, 10), ("2", 50, 20));
        var contract = await _w.AddContract(project.Id, null, Linked(boq.Items[0].Id, 40, 9), Own("خ-1", 3, 100));
        var (linkedId, ownId) = (contract.Items[0].Id, contract.Items[1].Id);

        var form = ContractForm(project.Id, contract.ContractorId, null, Own("خ-1", 5, 100, ownId), Linked(boq.Items[1].Id, 10, 20, linkedId));
        form.RowVersion = contract.RowVersion;
        var edited = await _w.As(Head, new UpdateSupervisionContractCommand(contract.Id, form));
        Assert.Equal((ownId, "خ-1", 5m), (edited.Items[0].Id, edited.Items[0].Code, edited.Items[0].Quantity));
        Assert.NotEqual(linkedId, edited.Items[1].Id);   // تغيّر ربطه: بند جديد
        Assert.Equal(("2", 700m), (edited.Items[1].Code, edited.Value));
        Assert.Equal(2, edited.Items.Count);

        var log = _w.LogOf(SupervisionEntityType.Contract, contract.Id).Last();
        Assert.Contains("القيمة: 660 ← 700", log.Details);
        Assert.Contains("البنود: (فارغ) ← أُضيف 1، حُذف 1، عُدّل 1 (المجموع 700)", log.Details);

        // رقم بند ليس من العقد
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.As(Head, new UpdateSupervisionContractCommand(contract.Id,
            ContractForm(project.Id, contract.ContractorId, null, Own("خ-1", 5, 100, 9999)))));
        // نسخة قديمة من الصفحة: بند حُذف منذ فُتحت، ثم بنود ما زالت كما هي
        Assert.Contains("أعد تحميل الصفحة", (await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.As(Head, new UpdateSupervisionContractCommand(contract.Id, form)))).Message);
        form.Items = [Own("خ-1", 6, 100, ownId)];
        Assert.Contains("عدّل مستخدم آخر هذا السجل", (await Assert.ThrowsAsync<SupervisionConflictException>(() => _w.As(Head, new UpdateSupervisionContractCommand(contract.Id, form)))).Message);
        Assert.Equal(700, (await Get(contract.Id)).Value);
    }

    [Fact]
    public async Task Signing_and_certifying_lock_the_contract_until_it_is_returned()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        Assert.True(contract.CanEdit && contract.CanSign && contract.CanCancel && contract.CanDelete);
        Assert.False(contract.CanCertify || contract.CanTerminate || contract.CanReturnToPreparation);

        Assert.Contains("رقم العقد مطلوب", (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _w.As(Head, new SignSupervisionContractCommand(contract.Id, new SupervisionContractSignFormDto { ContractDate = DateTime.Today })))).Message);
        await Assert.ThrowsAsync<ValidationException>(() =>
            _w.As(Head, new SignSupervisionContractCommand(contract.Id, new SupervisionContractSignFormDto { Number = "1", ContractDate = DateTime.Today.AddDays(1) })));

        var signed = await _w.Sign(contract.Id, "ع-15");
        Assert.Equal(("ع-15", "موقّع بانتظار التصديق"), (signed.Number, signed.StatusName));
        Assert.False(signed.CanEdit || signed.CanSign || signed.CanDelete);
        Assert.True(signed.CanCertify && signed.CanReturnToPreparation && signed.CanCancel && signed.CanTerminate);
        Assert.Contains("أعده إلى الإعداد بسبب لتعديله", (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _w.As(Head, new UpdateSupervisionContractCommand(contract.Id, ContractForm(project.Id, contract.ContractorId))))).Message);
        Assert.Contains("لا يُحذف", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionContractCommand(contract.Id)))).Message);

        Assert.Contains("لا يسبق تاريخ توقيع العقد", (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _w.As(Head, new CertifySupervisionContractCommand(contract.Id, new SupervisionContractCertifyFormDto { CertifiedDate = DateTime.Today.AddDays(-3) })))).Message);
        var certified = await _w.Certify(contract.Id);
        Assert.Equal(("مصدَّق بانتظار المباشرة", (DateTime?)DateTime.Today), (certified.StatusName, certified.CertifiedDate));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Certify(contract.Id));

        // خطأ إدخال: يعود إلى الإعداد بسبب، ويُمسح التاريخان ويبقيان في السجل
        await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new ReturnSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = " " })));
        var returned = await _w.As(Head, new ReturnSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "خطأ في القيمة" }));
        Assert.Equal((1, null, null, true), (returned.Status, returned.ContractDate, returned.CertifiedDate, returned.CanEdit));
        var log = _w.LogOf(SupervisionEntityType.Contract, contract.Id).Last();
        Assert.Contains("خطأ في القيمة", log.Details);
        Assert.Contains($"التصديق {DateTime.Today:yyyy/MM/dd}", log.Details);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new ReturnSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "مرة ثانية" })));
    }

    [Fact]
    public async Task Contract_numbers_are_unique()
    {
        var project = await _w.Open();
        var first = await _w.AddContract(project.Id);
        var second = await _w.AddContract(project.Id);
        await _w.Sign(first.Id, "ع-1");
        Assert.Contains("«ع-1» مستخدم في عقد آخر", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Sign(second.Id, " ع-1 "))).Message);
        await _w.Sign(second.Id, "ع-2");
    }

    [Fact]
    public async Task Cancel_before_commencement_and_terminate_after_signing()
    {
        var project = await _w.Open();
        var reason = new SupervisionReasonDto { Reason = "اعتذر المقاول" };

        var preparing = await _w.AddContract(project.Id);
        Assert.Contains("قيد الإعداد", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new TerminateSupervisionContractCommand(preparing.Id, reason)))).Message);
        var cancelled = await _w.As(Head, new CancelSupervisionContractCommand(preparing.Id, reason));
        Assert.Equal(("ملغى", "اعتذر المقاول"), (cancelled.StatusName, cancelled.ClosingReason));
        Assert.False(cancelled.CanEdit || cancelled.CanCancel || cancelled.CanTerminate || cancelled.CanAddGuarantee);
        Assert.Empty(cancelled.Warnings);

        var signed = await _w.AddContract(project.Id);
        await _w.Sign(signed.Id);
        await _w.Certify(signed.Id);
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == signed.Id).Status = SupervisionContractStatus.Running);
        Assert.Contains("لا يُلغى، ويُفسخ عند اللزوم", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new CancelSupervisionContractCommand(signed.Id, reason)))).Message);
        Assert.Equal("مفسوخ", (await _w.As(Head, new TerminateSupervisionContractCommand(signed.Id, reason))).StatusName);
        Assert.Equal((SupervisionLogAction.Cancelled, SupervisionLogAction.Closed),
            (_w.LogOf(SupervisionEntityType.Contract, preparing.Id).Last().Action, _w.LogOf(SupervisionEntityType.Contract, signed.Id).Last().Action));

        // انتهى أمرهما: لا يمنعان إكمال المشروع
        var seen = await _w.As(Head, new Application.Features.EngineeringSupervision.Projects.Queries.GetById.GetSupervisionProjectByIdQuery(project.Id));
        Assert.Equal((2, 0), (seen.ContractsCount, seen.OpenContractsCount));
        Assert.Contains(3, seen.AllowedStatuses);
    }

    [Fact]
    public async Task A_suspended_contractor_is_not_contracted_and_stays_in_his_contracts_with_a_warning()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        await _w.As(Head, new ChangeSupervisionContractorStatusCommand(contract.ContractorId,
            new SupervisionContractorStatusFormDto { Status = 2, Reason = "تأخر متكرر", Until = DateTime.Today.AddDays(10) }));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new CreateSupervisionContractCommand(ContractForm(project.Id, contract.ContractorId))));
        Assert.Contains($"موقوف حتى {DateTime.Today.AddDays(10):yyyy/MM/dd}: تأخر متكرر — لا يُتعاقد معه", error.Message);

        // عقده القائم يُعدَّل ولا يُوقَّع
        var form = ContractForm(project.Id, contract.ContractorId);
        form.Title = "أعمال كهربائية";
        var edited = await _w.As(Head, new UpdateSupervisionContractCommand(contract.Id, form));
        Assert.Contains("المقاول موقوف: تأخر متكرر", edited.Warnings);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Sign(contract.Id));

        // انتهت المدة
        _w.Change(db => db.SupervisionContractors.Single(c => c.Id == contract.ContractorId).StatusUntil = DateTime.Today.AddDays(-1));
        await _w.Sign(contract.Id);
    }

    [Fact]
    public async Task Warnings_tell_what_needs_a_look_without_blocking()
    {
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1", 100, 10));
        await _w.AddContract(project.Id, null, Linked(boq.Items[0].Id, 70, 10));
        var second = await _w.AddContract(project.Id, 500, Linked(boq.Items[0].Id, 40, 10));
        Assert.Equal(70, second.Items[0].OtherContractsQuantity);
        Assert.Equal(["قيمة العقد (500) لا تساوي مجموع بنوده (400)", "بنود كميتها مع عقود المشروع الأخرى أكبر من كمية جدول الكميات: 1"], second.Warnings);

        // التأمين النهائي 10% من 500 = 50، يُطلب من التوقيع
        Assert.Contains("التأمين النهائي المحجوز (0) أقل من المطلوب (50 دولار أمريكي)", (await _w.Sign(second.Id)).Warnings);
        await _w.AddGuarantee(second.Id, 50);
        var covered = await Get(second.Id);
        Assert.Equal((50m, 50m), (covered.FinalGuaranteeRequired, covered.FinalGuaranteeHeld));
        Assert.DoesNotContain(covered.Warnings, w => w.Contains("التأمين النهائي"));
    }

    [Fact]
    public async Task Priced_items_are_imported_and_linked_by_code()
    {
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1", 100, 10), ("2", 50, 20), ("3", 5, null), ("3", 6, null));
        var contract = await _w.AddContract(project.Id, null, Linked(boq.Items[0].Id, 1, 1));
        var keptId = contract.Items[0].Id;

        MemoryStream File() => ItemsFile.With(
            ["1", null, "نص يُهمل", "سم", 90, 8.5],
            ["2", null, "وصف 2", "م3", 60, 19],
            ["خ-1", null, "بند إضافي", "عدد", 2, 30],
            ["3", null, "لا يطابق", "م3", 1, 1]);
        var preview = await _w.As(Head, new ImportSupervisionContractItemsCommand(contract.Id, File(), DryRun: true));
        Assert.Equal((4, 4, 1966m), (preview.Total, preview.Valid, preview.Amount));
        Assert.Equal(["", "الكمية مع عقود المشروع الأخرى أكبر من كمية الجدول (50)", "ليس في جدول الكميات — يدخل بنداً خاصاً بالعقد",
            "الكود مكرر في جدول الكميات ولم يحسمه الوصف — يدخل بنداً خاصاً بالعقد"], preview.Rows.Select(r => r.Message));
        Assert.Single((await Get(contract.Id)).Items);

        await _w.As(Head, new ImportSupervisionContractItemsCommand(contract.Id, File(), DryRun: false));
        var saved = await Get(contract.Id);
        Assert.Equal((keptId, "وصف 1", "م3", 765m), (saved.Items[0].Id, saved.Items[0].Description, saved.Items[0].Unit, saved.Items[0].Total));
        Assert.Equal([true, true, false, false], saved.Items.Select(i => i.BoqItemId != null));
        Assert.Equal(1966, saved.Value);   // القيمة كانت تتبع البنود فتبعتها

        // السعر مطلوب، والبند مرة واحدة
        var bad = await _w.As(Head, new ImportSupervisionContractItemsCommand(contract.Id, ItemsFile.With(["1", null, "أ", "م", 1, null], ["2", null, "ب", "م", 1, 1], ["2", null, "ب", "م", 1, 1]), DryRun: true));
        Assert.Contains("السعر الإفرادي مطلوب", bad.Rows[0].Message);
        Assert.Contains("البند مكرر في الملف", bad.Rows[2].Message);

        // قيمة كُتبت مستقلة لا يغيّرها الاستيراد
        var form = ContractForm(project.Id, contract.ContractorId, 2500, Linked(boq.Items[0].Id, 90, 8.5m, keptId));
        await _w.As(Head, new UpdateSupervisionContractCommand(contract.Id, form));
        await _w.As(Head, new ImportSupervisionContractItemsCommand(contract.Id, File(), DryRun: false));
        Assert.Equal((2500m, 1966m), ((await Get(contract.Id)).Value, (await Get(contract.Id)).ItemsTotal));
    }

    [Fact]
    public async Task Only_a_fresh_contract_is_deleted()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id, null, Own("1", 1, 1));
        var guarantee = await _w.AddGuarantee(contract.Id);
        Assert.False((await Get(contract.Id)).CanDelete);
        Assert.Contains("للعقد كفالات أو وثائق أو مرفقات", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionContractCommand(contract.Id)))).Message);
        await _w.As(Head, new Application.Features.EngineeringSupervision.Guarantees.Commands.Delete.DeleteSupervisionGuaranteeCommand(guarantee.Id));
        await _w.As(Head, new DeleteSupervisionContractCommand(contract.Id));
        Assert.Empty(_w.Read(db => db.SupervisionContracts.ToList()));
        // بنوده تحذفها القاعدة معه (القاعدة في الذاكرة لا تفعل)
        Assert.Equal(DeleteBehavior.Cascade, _w.Read(db => db.Model.FindEntityType(typeof(SupervisionContractItem))!
            .GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(SupervisionContract)).DeleteBehavior));
    }

    [Fact]
    public async Task Another_branch_sees_no_contract_and_a_reader_gets_no_flags()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(contract.Id, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new CreateSupervisionContractCommand(ContractForm(project.Id, contract.ContractorId))));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new CancelSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "س" })));
        Assert.Equal(0, (await _w.As(Stranger, new GetSupervisionContractsQuery(new SupervisionContractFilterDto()))).TotalCount);

        var seen = await Get(contract.Id, Follower);
        Assert.False(seen.CanEdit || seen.CanAttach || seen.CanDelete || seen.CanSign || seen.CanCertify || seen.CanCancel || seen.CanTerminate || seen.CanAddGuarantee);
    }
}
