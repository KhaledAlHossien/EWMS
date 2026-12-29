using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByContractor;
using Application.Features.EngineeringSupervision.Contractors.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Contractors.Commands.Create;
using Application.Features.EngineeringSupervision.Contractors.Commands.Delete;
using Application.Features.EngineeringSupervision.Contractors.Commands.Update;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetAll;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetOptions;
using Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Create;
using Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Delete;
using Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Update;
using Application.Features.EngineeringSupervision.ExecutingBranches.Queries.GetAll;
using Application.Features.EngineeringSupervision.Lookups.Queries.GetEmployees;
using Application.Features.EngineeringSupervision.Lookups.Queries.GetEnums;
using Application.Features.EngineeringSupervision.Settings.Commands.Update;
using Application.Features.EngineeringSupervision.Settings.Queries.Get;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>سجل المقاولين المشترك، قائمة الأفرع التنفيذية، إعدادات الفرع، والقوائم</summary>
public sealed class SupervisionRegistersTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static SupervisionContractorFormDto Contractor(string name, string? nationalId = null, string? register = null) =>
        new() { Kind = 1, Name = name, NationalId = nationalId, CommercialRegister = register };

    [Fact]
    public async Task Contractors_are_one_register_for_every_branch_without_duplicates()
    {
        var form = Contractor(" شركة البناء ", "0101", "س-5");
        form.Phone = "0933 123 456";
        form.UnionMembershipExpiry = DateTime.Today.AddDays(-1);
        var first = await _w.As(Head, new CreateSupervisionContractorCommand(form));
        Assert.Equal(("شركة البناء", "0933123456", true), (first.Name, first.Phone, first.IsEligible));
        Assert.Contains("انتهت عضويته", Assert.Single(first.Warnings));

        Assert.Contains("مسجّل للمقاول «شركة البناء»", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Stranger, new CreateSupervisionContractorCommand(Contractor("غيره", "0101"))))).Message);
        Assert.Contains("السجل التجاري مسجّل", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Stranger, new CreateSupervisionContractorCommand(Contractor("غيره", null, "س-5"))))).Message);

        // يراه ويعدّله فرع آخر، ويظهر ذلك في سجله
        var edit = Contractor("شركة البناء الحديث", "0101", "س-5");
        edit.RowVersion = first.RowVersion;
        await _w.As(Stranger, new UpdateSupervisionContractorCommand(first.Id, edit));
        var log = (await _w.As(Head, new GetSupervisionContractorLogQuery(first.Id, 1, 50))).Items.First();
        Assert.Equal("رئيس فرع آخر", log.UserName);
        Assert.Contains("الاسم: شركة البناء ← شركة البناء الحديث", log.Details);
        Assert.Contains("عدّل مستخدم آخر", (await Assert.ThrowsAsync<SupervisionConflictException>(() => _w.As(Head, new UpdateSupervisionContractorCommand(first.Id, edit)))).Message);

        // يرى فقط: لا أعلام
        var seen = Assert.Single((await _w.As(Follower, new GetSupervisionContractorsQuery(new SupervisionContractorFilterDto { Search = "الحديث" }))).Items);
        Assert.False(seen.CanEdit || seen.CanDelete || seen.CanChangeStatus);
    }

    [Fact]
    public async Task A_suspension_has_a_reason_and_an_end()
    {
        var contractor = await _w.AddContractor();
        Task Status(int status, string? reason = null, DateTime? until = null) => _w.As(Head, new ChangeSupervisionContractorStatusCommand(contractor.Id,
            new SupervisionContractorStatusFormDto { Status = status, Reason = reason, Until = until, DecisionNumber = "ق-3", DecisionDate = DateTime.Today }));

        await Assert.ThrowsAsync<ValidationException>(() => Status(3));
        await Assert.ThrowsAsync<ValidationException>(() => Status(2, "تأخر", DateTime.Today.AddDays(-1)));
        Assert.Contains("نشط أصلاً", (await Assert.ThrowsAsync<InvalidOperationException>(() => Status(1))).Message);
        await Status(3, "غش في المواد");

        var option = Assert.Single(await _w.As(Head, new GetSupervisionContractorOptionsQuery("البناء")));
        Assert.Equal((false, "محروم من التعاقد", "غش في المواد"), (option.IsEligible, option.StatusName, option.StatusReason));
        var log = (await _w.As(Head, new GetSupervisionContractorLogQuery(contractor.Id, 1, 50))).Items.First();
        Assert.Equal("نشط ← محروم من التعاقد\nالسبب: غش في المواد\nالقرار: ق-3 تاريخ " + DateTime.Today.ToString("yyyy/MM/dd") + "\nالمدة: حتى إشعار آخر", log.Details);

        await Status(1);
        Assert.True(Assert.Single(await _w.As(Head, new GetSupervisionContractorOptionsQuery(null))).IsEligible);
    }

    [Fact]
    public async Task A_contractor_with_contracts_is_not_deleted()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        Assert.Contains("لا يُحذف مقاول له عقود", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionContractorCommand(contract.ContractorId)))).Message);
        var free = await _w.AddContractor("بلا عقود");
        Assert.True(free.CanDelete);
        await _w.As(Head, new DeleteSupervisionContractorCommand(free.Id));
        Assert.Equal(SupervisionLogAction.Deleted, _w.LogOf(SupervisionEntityType.Contractor, free.Id).Last().Action);
    }

    [Fact]
    public async Task Executing_branches_are_a_list_of_each_supervision_branch()
    {
        Assert.Contains("موجود في قائمة", (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _w.As(Head, new CreateSupervisionExecutingBranchCommand(new SupervisionExecutingBranchFormDto { Name = " تنفيذ دمشق " })))).Message);
        var added = await _w.As(Head, new CreateSupervisionExecutingBranchCommand(new SupervisionExecutingBranchFormDto { Name = "تنفيذ حلب", BranchId = OtherBranch }));
        Assert.Equal((Branch, true), (added.BranchId, added.CanDelete));   // في فرعه هو، والاسم نفسه في فرع آخر مسموح

        Assert.Equal(["تنفيذ حلب", "تنفيذ دمشق"], (await _w.As(Head, new GetSupervisionExecutingBranchesQuery(null, false))).Select(b => b.Name).Order());
        Assert.Single(await _w.As(Stranger, new GetSupervisionExecutingBranchesQuery(null, false)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionExecutingBranchesQuery(Branch, false)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new DeleteSupervisionExecutingBranchCommand(added.Id)));

        await _w.Open();
        Assert.Contains("عطّله ليختفي", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionExecutingBranchCommand(Executing)))).Message);
        await _w.As(Head, new UpdateSupervisionExecutingBranchCommand(Executing, new SupervisionExecutingBranchFormDto { Name = "تنفيذ دمشق وريفها", IsActive = false }));
        Assert.Equal(["تنفيذ حلب"], (await _w.As(Head, new GetSupervisionExecutingBranchesQuery(null, true))).Select(b => b.Name));
        await _w.As(Head, new DeleteSupervisionExecutingBranchCommand(added.Id));
    }

    [Fact]
    public async Task Settings_start_from_defaults_and_two_first_saves_do_not_overwrite_each_other()
    {
        var defaults = await _w.As(Head, new GetSupervisionSettingsQuery(null));
        Assert.False(defaults.IsSaved);
        Assert.Null(defaults.RowVersion);
        Assert.Equal((30, 3, 30, 15), (defaults.StaleProjectDays, defaults.VisitEntryDays, defaults.GuaranteeFirstAlertDays, defaults.GuaranteeSecondAlertDays));

        SupervisionSettingsFormDto Form(int stale, byte[]? version, int second = 10) => new()
        {
            Terms = defaults.Terms, StaleProjectDays = stale, VisitEntryDays = 3, GuaranteeFirstAlertDays = 20, GuaranteeSecondAlertDays = second, RowVersion = version
        };
        await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new UpdateSupervisionSettingsCommand(Form(20, null, second: 20))));
        var saved = await _w.As(Head, new UpdateSupervisionSettingsCommand(Form(20, null)));
        Assert.Equal((true, "رئيس الإشراف", 20), (saved.IsSaved, saved.UpdatedByName, saved.StaleProjectDays));
        // من فتح الصفحة قبل أول حفظ، ومن فتحها قبل آخر حفظ
        Assert.Contains("حفظ مستخدم آخر", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new UpdateSupervisionSettingsCommand(Form(25, null))))).Message);
        await _w.As(Head, new UpdateSupervisionSettingsCommand(Form(25, saved.RowVersion)));
        Assert.Contains("عدّل مستخدم آخر", (await Assert.ThrowsAsync<SupervisionConflictException>(() => _w.As(Head, new UpdateSupervisionSettingsCommand(Form(26, saved.RowVersion))))).Message);

        Assert.Contains("تنبيه مشروع بلا تحديث (يوم): 20 ← 25", _w.LogOf(SupervisionEntityType.Settings, Branch).Last().Details);
        Assert.False((await _w.As(Stranger, new GetSupervisionSettingsQuery(null))).IsSaved);   // لكل فرع إعداداته
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionSettingsQuery(Branch)));
        Assert.False((await _w.As(Follower, new GetSupervisionSettingsQuery(null))).CanEdit);
    }

    [Fact]
    public async Task Pickers_show_the_branch_employees_and_every_enum_has_an_arabic_name()
    {
        _w.Change(db => db.Users.Single(u => u.Id == Head).IsActive = true);
        Assert.Equal(["المتابع", "رئيس الإشراف"], (await _w.As(Head, new GetSupervisionEmployeesQuery(null))).Select(e => e.FullName).Order());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Head, new GetSupervisionEmployeesQuery(OtherBranch)));
        Assert.Contains("اختر فرع الإشراف", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Organization, new GetSupervisionEmployeesQuery(null)))).Message);
        Assert.Equal(2, (await _w.As(Organization, new GetSupervisionEmployeesQuery(Branch))).Count);

        var enums = await _w.As(Head, new GetSupervisionEnumsQuery());
        Assert.Equal(34, enums.Count);
        // كل نموذج يعرض نتائجه وحدها: فحص الزيارة، وفحص لجنة الجودة
        Assert.Equal([1, 3, 5], enums["checkResult"].Select(v => v.Value));
        Assert.Equal([(1, "مطابق"), (2, "مطابق مع ملاحظات"), (3, "غير مطابق جزئياً"), (4, "عدم مطابقة جسيمة أو حرجة")], enums["qualityCheckResult"].Select(v => (v.Value, v.Name)));
        Assert.Equal([1, 2, 3], enums["visitType"].Select(v => v.Value));
        Assert.All(enums.Values.SelectMany(v => v), v => Assert.Contains(v.Name, c => c is >= '\u0621' and <= '\u064A'));
    }
}
