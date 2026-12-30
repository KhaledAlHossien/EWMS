using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByProject;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Projects.Commands.Delete;
using Application.Features.EngineeringSupervision.Projects.Commands.Update;
using Application.Features.EngineeringSupervision.Projects.Queries.GetAll;
using Application.Features.EngineeringSupervision.Projects.Queries.GetById;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>مشروع الإشراف: فتحه بأمر التنفيذ، هويته، حالاته، حذفه، وحدود الفرع</summary>
public sealed class SupervisionProjectTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    // قرار المستخدم 2026-12-26: لا يُفتح المشروع قبل وصول رقم أمر التنفيذ وتاريخه
    [Fact]
    public async Task A_project_opens_only_with_the_execution_order_number_and_date()
    {
        var form = StudyForm();
        form.ExecutionOrderNumber = " ";
        form.ExecutionOrderDate = default;
        var error = await Assert.ThrowsAsync<ValidationException>(() => _w.Open(form));
        Assert.Contains(error.Errors, e => e.ErrorMessage.Contains("رقم أمر التنفيذ مطلوب"));
        Assert.Contains(error.Errors, e => e.ErrorMessage.Contains("تاريخ أمر التنفيذ مطلوب"));

        form = StudyForm();
        form.ExecutionOrderDate = DateTime.Today.AddDays(1);
        error = await Assert.ThrowsAsync<ValidationException>(() => _w.Open(form));
        Assert.Contains(error.Errors, e => e.ErrorMessage.Contains("لا يكون في المستقبل"));

        // التعديل أيضاً لا يفرغهما
        var project = await _w.Open();
        form = ProjectForm();
        form.ExecutionOrderNumber = "";
        await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, form)));
    }

    [Fact]
    public async Task A_study_project_takes_its_identity_from_the_study()
    {
        var form = StudyForm();
        form.Code = "مزوّر";
        form.Name = "اسم آخر";
        form.GovernorateCode = "SY02";
        var project = await _w.Open(form);

        Assert.Equal(("0-26-1/R", "تأهيل مدرسة الميدان", "وزارة التربية", "مديرية التربية"), (project.Code, project.Name, project.OwnerName, project.SubOwnerName));
        Assert.Equal(("SY01", "الميدان", (int)StudyWorkType.MaintenanceAndRestoration), (project.GovernorateCode, project.Area, project.WorkType));
        Assert.Equal((Study, 1, 1, false), (project.StudyProjectId, project.StudyVersion, project.StudyCurrentVersion, project.HasNewerStudyVersion));
        Assert.Equal(Site, project.SiteId);
        Assert.Equal(("أمر-20", "جارٍ", "تنفيذ دمشق"), (project.ExecutionOrderNumber, project.StatusName, project.ExecutingBranchName));
        Assert.True(project.CanViewStudyFiles);

        // تعديلها لا يغيّر الهوية ولا موقع الدراسة
        form.ExecutionOrderNumber = "أمر-21";
        form.SiteId = null;
        var updated = await _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, form));
        Assert.Equal(("0-26-1/R", "أمر-21", (int?)Site), (updated.Code, updated.ExecutionOrderNumber, updated.SiteId));
    }

    [Fact]
    public async Task One_project_per_study_and_only_after_it_is_delivered()
    {
        await _w.Open(StudyForm());
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Open(StudyForm()));
        Assert.Contains("مشروع واحد لكل دراسة", error.Message);

        _w.AddStudy(101, "0-26-2/R", "دراسة جارية", StudyProjectStatus.Running);
        error = await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Open(StudyForm(101)));
        Assert.Contains("لم تُسلَّم هذه الدراسة بعد", error.Message);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.Open(StudyForm(999)));
    }

    [Fact]
    public async Task An_existing_project_without_a_study_needs_its_identity()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() => _w.Open(new SupervisionProjectFormDto
        {
            ExecutingBranchId = Executing,
            ExecutionOrderNumber = "أمر-1",
            ExecutionOrderDate = DateTime.Today
        }));
        foreach (var expected in new[] { "كود المشروع مطلوب", "اسم المشروع مطلوب", "اختر الجهة المالكة", "اختر المحافظة", "اختر طبيعة المشروع" })
            Assert.Contains(error.Errors, e => e.ErrorMessage.Contains(expected));

        var form = ProjectForm();
        form.OwnerBeneficiaryId = Owner;
        form.SubBeneficiaryId = SubOwner;
        form.OwnerName = "اسم يُهمل";
        var project = await _w.Open(form);
        Assert.Equal(("وزارة التربية", "مديرية التربية"), (project.OwnerName, project.SubOwnerName));
        Assert.Null(project.StudyProjectId);
        Assert.False(project.CanViewStudyFiles);

        // الكود فريد في الفرع
        var duplicate = await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Open(ProjectForm()));
        Assert.Contains("مستخدم في مشروع إشراف آخر", duplicate.Message);
    }

    [Fact]
    public async Task A_renamed_or_disabled_owner_does_not_break_the_project()
    {
        var form = ProjectForm();
        form.OwnerBeneficiaryId = Owner;
        var project = await _w.Open(form);
        _w.Change(db =>
        {
            var owner = db.StudyBeneficiaries.Single();
            owner.Name = "وزارة التربية والتعليم";
            owner.IsActive = false;
        });
        form.Notes = "ملاحظة";
        Assert.Equal("وزارة التربية", (await _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, form))).OwnerName);

        form = ProjectForm("E-2");
        form.OwnerBeneficiaryId = Owner;
        Assert.Contains("معطّلة", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Open(form))).Message);
    }

    [Fact]
    public async Task The_references_must_belong_to_the_supervision_branch()
    {
        var form = ProjectForm();
        form.ExecutingBranchId = OtherExecuting;
        Assert.Contains("ليس من قائمة فرع الإشراف", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Open(form))).Message);

        form = ProjectForm();
        form.FollowerUserId = StudyEngineer;
        Assert.Contains("ليس من موظفي فرع الإشراف", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Open(form))).Message);

        form = ProjectForm();
        form.SiteId = 77;
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.Open(form));

        // فرع تنفيذي عُطّل يبقى في مشروعه ولا يُختار لغيره
        var project = await _w.Open();
        _w.Change(db => db.SupervisionExecutingBranches.Single(b => b.Id == Executing).IsActive = false);
        form = ProjectForm();
        form.Notes = "بعد التعطيل";
        Assert.Equal(Executing, (await _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, form))).ExecutingBranchId);
        Assert.Contains("معطّل", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Open(ProjectForm("E-2")))).Message);
    }

    [Fact]
    public async Task The_follower_is_told_once_and_not_when_he_chose_himself()
    {
        var project = await _w.Open();
        var note = Assert.Single(_w.NotesOf(Follower));
        Assert.Equal((NotificationType.SupervisionProjectAssigned, "SupervisionProject", (int?)project.Id), (note.Type, note.RelatedEntityType, note.RelatedEntityId));

        await _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, ProjectForm()));
        Assert.Single(_w.NotesOf(Follower));

        var form = ProjectForm();
        form.FollowerUserId = Head;
        await _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, form));
        Assert.Empty(_w.NotesOf(Head));
    }

    [Fact]
    public async Task Status_moves_need_reasons_and_lock_the_project()
    {
        var project = await _w.Open();
        await _w.AddFinished(project.Id);
        Assert.Equal([2, 3, 4], (await _w.Project(project.Id)).AllowedStatuses);

        Task Move(SupervisionProjectStatus to, string? reason = null) =>
            _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = (int)to, Reason = reason }));

        Assert.Contains("اكتب سبب", (await Assert.ThrowsAsync<InvalidOperationException>(() => Move(SupervisionProjectStatus.Suspended))).Message);
        await Move(SupervisionProjectStatus.Suspended, "توقف التمويل");
        var suspended = await _w.As(Head, new GetSupervisionProjectByIdQuery(project.Id));
        Assert.Equal(("معلّق", "توقف التمويل"), (suspended.StatusName, suspended.StatusReason));
        Assert.True(suspended.CanEdit);
        Assert.Equal([1, 4], suspended.AllowedStatuses);
        Assert.Contains("أعده إلى «جارٍ» أولاً", (await Assert.ThrowsAsync<InvalidOperationException>(() => Move(SupervisionProjectStatus.Completed))).Message);

        await Move(SupervisionProjectStatus.Running);
        await Move(SupervisionProjectStatus.Completed);
        var completed = await _w.As(Head, new GetSupervisionProjectByIdQuery(project.Id));
        Assert.False(completed.CanEdit || completed.CanImportBoq || completed.CanAddContract);
        Assert.Null(completed.StatusReason);
        Assert.Contains("أعده إلى «جارٍ» أولاً",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, ProjectForm())))).Message);

        // إعادة فتح المكتمل بسبب
        await Assert.ThrowsAsync<InvalidOperationException>(() => Move(SupervisionProjectStatus.Running));
        await Move(SupervisionProjectStatus.Running, "أعمال إضافية");
        Assert.Equal(5, _w.LogOf(SupervisionEntityType.Project, project.Id).Count);   // فتح + أربعة تغييرات
    }

    [Fact]
    public async Task A_project_is_completed_only_after_a_contract_was_carried_out_in_it()
    {
        var project = await _w.Open();
        Task Move(SupervisionProjectStatus to) =>
            _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = (int)to, Reason = "سبب" }));
        async Task NotYet()
        {
            Assert.Equal([2, 4], (await _w.Project(project.Id)).AllowedStatuses);
            Assert.StartsWith("ليس في المشروع عقد مستلم نهائياً أو مفسوخ", (await Assert.ThrowsAsync<InvalidOperationException>(() => Move(SupervisionProjectStatus.Completed))).Message);
        }

        await NotYet();   // بلا عقود
        var contract = await _w.AddContract(project.Id);
        void Becomes(SupervisionContractStatus status) => _w.Change(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).Status = status);
        Becomes(SupervisionContractStatus.Cancelled);
        await NotYet();   // الملغى لا يُحسب

        Becomes(SupervisionContractStatus.Terminated);
        Assert.Equal((1, 0, 1), ((await _w.Project(project.Id)).ContractsCount, (await _w.Project(project.Id)).OpenContractsCount, (await _w.Project(project.Id)).ExecutedContractsCount));
        Assert.Equal([2, 3, 4], (await _w.Project(project.Id)).AllowedStatuses);
        await Move(SupervisionProjectStatus.Completed);
        Assert.Equal("مكتمل", (await _w.Project(project.Id)).StatusName);

        // ما اكتمل بلا عقد قبل هذه القاعدة يُعاد إلى جارٍ، ثم يُلغى
        var old = await _w.Open(ProjectForm("E-2"));
        _w.Change(db => db.SupervisionProjects.Single(p => p.Id == old.Id).Status = SupervisionProjectStatus.Completed);
        Assert.Equal([1], (await _w.Project(old.Id)).AllowedStatuses);
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(old.Id, new SupervisionProjectStatusFormDto { Status = 1, Reason = "أُكمل خطأً" }));
        Assert.Equal([2, 4], (await _w.Project(old.Id)).AllowedStatuses);
    }

    [Fact]
    public async Task Open_contracts_and_held_guarantees_block_the_end()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        Task Move(SupervisionProjectStatus to) =>
            _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = (int)to, Reason = "سبب" }));

        foreach (var to in new[] { SupervisionProjectStatus.Completed, SupervisionProjectStatus.Cancelled })
            Assert.Contains("عقود لم ينتهِ أمرها (1)", (await Assert.ThrowsAsync<InvalidOperationException>(() => Move(to))).Message);
        Assert.Equal([2], (await _w.As(Head, new GetSupervisionProjectByIdQuery(project.Id))).AllowedStatuses);

        var guarantee = await _w.AddGuarantee(contract.Id);
        _w.Change(db => db.SupervisionContracts.Single().Status = SupervisionContractStatus.FinallyAccepted);
        Assert.Contains("كفالات محجوزة (1)", (await Assert.ThrowsAsync<InvalidOperationException>(() => Move(SupervisionProjectStatus.Completed))).Message);

        _w.Change(db => db.SupervisionGuarantees.Single(g => g.Id == guarantee.Id).Status = SupervisionGuaranteeStatus.Released);
        await Move(SupervisionProjectStatus.Completed);
    }

    [Fact]
    public async Task Only_an_empty_project_is_deleted_and_its_study_is_ready_again()
    {
        var project = await _w.Open(StudyForm());
        var boq = await _w.AddBoq(project.Id, ("1", 10, 5));
        Assert.Contains("لا يُحذف", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionProjectCommand(project.Id)))).Message);
        Assert.False((await _w.As(Head, new GetSupervisionProjectByIdQuery(project.Id))).CanDelete);

        _w.Change(db => db.SupervisionBoqs.Remove(db.SupervisionBoqs.Single(b => b.Id == boq.Id)));
        await _w.As(Head, new DeleteSupervisionProjectCommand(project.Id));
        var last = _w.LogOf(SupervisionEntityType.Project, project.Id).Last();
        Assert.Equal((SupervisionLogAction.Deleted, (int?)null), (last.Action, last.ProjectId));   // يبقى بعد حذف سجل المشروع معه
        await _w.Open(StudyForm());
    }

    [Fact]
    public async Task Another_branch_sees_and_changes_nothing()
    {
        var project = await _w.Open();
        Assert.Equal(0, (await _w.As(Stranger, new GetSupervisionProjectsQuery(new SupervisionProjectFilterDto()))).TotalCount);
        Assert.Equal(0, (await _w.As(Stranger, new GetSupervisionProjectsQuery(new SupervisionProjectFilterDto { BranchId = Branch }))).TotalCount);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionProjectByIdQuery(project.Id)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new UpdateSupervisionProjectCommand(project.Id, ProjectForm())));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new DeleteSupervisionProjectCommand(project.Id)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionProjectLogQuery(project.Id, 1, 50)));

        // من يعرض فقط: لا أعلام تعديل
        var seen = await _w.As(Follower, new GetSupervisionProjectByIdQuery(project.Id));
        Assert.False(seen.CanEdit || seen.CanDelete || seen.CanImportBoq || seen.CanAddContract);
        Assert.Empty(seen.AllowedStatuses);

        // نظرة المؤسسة ترى الكل وتختار الفرع عند الفتح
        Assert.Equal(1, (await _w.As(Organization, new GetSupervisionProjectsQuery(new SupervisionProjectFilterDto()))).TotalCount);
        Assert.Contains("اختر فرع الإشراف", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Open(ProjectForm("E-9"), Organization))).Message);
        var form = ProjectForm("E-9");
        form.BranchId = Branch;
        Assert.Equal(Branch, (await _w.Open(form, Organization)).BranchId);

        // وصاحب الفرع لا يختار غيره: يُفتح في فرعه
        form = ProjectForm("E-10");
        form.BranchId = OtherBranch;
        Assert.Equal(Branch, (await _w.Open(form)).BranchId);
    }

    [Fact]
    public async Task Filters_and_paging_of_the_list()
    {
        await _w.Open(StudyForm());
        for (var i = 1; i <= 3; i++) await _w.Open(ProjectForm($"E-{i}"));
        async Task<int> Count(SupervisionProjectFilterDto filter, int user = Head) => (await _w.As(user, new GetSupervisionProjectsQuery(filter))).TotalCount;

        Assert.Equal(4, await Count(new()));
        Assert.Equal(1, await Count(new() { Search = "وزارة" }));
        Assert.Equal(3, await Count(new() { Search = "أمر-15" }));
        Assert.Equal(1, await Count(new() { WorkType = (int)StudyWorkType.MaintenanceAndRestoration }));
        Assert.Equal(4, await Count(new() { SiteId = Site, ExecutingBranchId = Executing, GovernorateCode = "SY01", Status = 1 }));
        Assert.Equal(0, await Count(new() { Mine = true }));
        Assert.Equal(4, await Count(new() { Mine = true }, Follower));
        Assert.Equal(1, await Count(new() { From = DateTime.Today.AddDays(-1) }));

        var page = await _w.As(Head, new GetSupervisionProjectsQuery(new SupervisionProjectFilterDto { Page = 2, PageSize = 3 }));
        Assert.Equal((4, 1), (page.TotalCount, page.Items.Count()));
        Assert.Equal("0-26-1/R", page.Items.Single().Code);   // الأقدم في الصفحة الأخيرة
    }

    [Fact]
    public async Task An_edit_logs_what_changed_and_a_stale_copy_is_refused()
    {
        var project = await _w.Open();
        var form = ProjectForm();
        form.Name = "تأهيل طريق المطار";
        form.RowVersion = project.RowVersion;
        await _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, form));
        var edit = _w.LogOf(SupervisionEntityType.Project, project.Id).Last();
        Assert.Equal((SupervisionLogAction.Edited, "الاسم: تأهيل طريق ← تأهيل طريق المطار"), (edit.Action, edit.Details));

        // نسخة قديمة: عدّلها غيره
        form.Name = "اسم ثالث";
        var stale = await Assert.ThrowsAsync<SupervisionConflictException>(() => _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, form)));
        Assert.Contains("عدّل مستخدم آخر هذا السجل", stale.Message);

        // حفظ بلا تغيير لا يُسجَّل
        form.Name = "تأهيل طريق المطار";
        form.RowVersion = null;
        await _w.As(Head, new UpdateSupervisionProjectCommand(project.Id, form));
        Assert.Equal(2, _w.LogOf(SupervisionEntityType.Project, project.Id).Count);

        var log = await _w.As(Follower, new GetSupervisionProjectLogQuery(project.Id, 1, 50));
        Assert.Equal((2, "رئيس الإشراف", "تعديل"), (log.TotalCount, log.Items.First().UserName, log.Items.First().ActionName));
    }

    [Fact]
    public async Task A_running_project_without_updates_is_stale()
    {
        var project = await _w.Open();
        Assert.False(project.IsStale);
        _w.Change(db =>
        {
            foreach (var log in db.SupervisionActivityLogs) log.CreatedAt = DateTime.Now.AddDays(-31);
        });
        var stale = await _w.As(Head, new GetSupervisionProjectByIdQuery(project.Id));
        Assert.True(stale.IsStale);
        Assert.Equal(DateTime.Today.AddDays(-31), stale.LastActivityAt.Date);

        // إعدادات الفرع تغيّر المدة
        _w.Change(db => db.SupervisionSettings.Add(new SupervisionSettings
        {
            BranchId = Branch,
            UpdatedByUserId = Head,
            StaleProjectDays = 60,
            VisitEntryDays = 3,
            GuaranteeFirstAlertDays = 30,
            GuaranteeSecondAlertDays = 15
        }));
        Assert.False((await _w.As(Head, new GetSupervisionProjectByIdQuery(project.Id))).IsStale);
    }
}
