using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.Projects.Commands.ChangeEndDate;
using Application.Features.CentralStudies.Projects.Commands.Reopen;
using Application.Features.CentralStudies.Stages.Commands.ChangeEndDate;
using Application.Features.CentralStudies.Stages.Commands.Reopen;
using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.Notifications;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Infrastructure.Persistence.Repositories.Identity;
using Infrastructure.Persistence.Repositories.Notifications;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// طلب الواجهة وقرارات المستخدم 2026-12-20: سقف أوزان المراحل 100%، نسبة الإنجاز لا تنقص، تعديل تواريخ النهاية بسبب،
/// إعادة فتح المشروع المسلَّم كإصدار جديد (أعمال الأقسام ثم ضبط الجودة وحدهما)، وتذكيرات اقتراب النهاية وبلوغ 80%.
/// </summary>
public sealed partial class StudyProjectPlanTests
{
    [Fact]
    public async Task The_work_stage_weights_of_a_project_do_not_exceed_100()
    {
        for (var i = 1; i <= 5; i++) await Create(ProjectManagement, CentralProject, $"مرحلة {i}", Architecture);   // 5 × 20 = 100
        var over = await Assert.ThrowsAsync<InvalidOperationException>(() => Create(ProjectManagement, CentralProject, "مرحلة 6", Architecture));
        Assert.Contains("لا يتجاوز 100%", over.Message);

        // تخفيض وزن يبقى مسموحاً، وزيادته فوق المتاح مرفوضة
        var first = _db.ProjectStages.AsNoTracking().Single(s => s.ProjectId == CentralProject && s.Name == "مرحلة 1");
        await Update(ProjectManagement, first.Id, new StudyStageFormDto { ProjectId = CentralProject, Name = first.Name, Weight = 10, ResponsibleDepartmentId = Architecture });
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Update(ProjectManagement, first.Id, new StudyStageFormDto { ProjectId = CentralProject, Name = first.Name, Weight = 30, ResponsibleDepartmentId = Architecture }));
    }

    [Fact]
    public void The_weight_cap_checks_only_an_increase()
    {
        StudyRules.EnsureWeightTotal([60, 40], 40, 40, StudyRules.StageWeightsName);   // بلا تغيير: مقبول ولو اكتمل المجموع
        StudyRules.EnsureWeightTotal([60, 50], 10, 20, StudyRules.TaskWeightsName);    // بيانات قديمة فوق السقف: التخفيض مقبول
        Assert.Throws<InvalidOperationException>(() => StudyRules.EnsureWeightTotal([60, 30], 20, 0, StudyRules.TaskWeightsName));
    }

    [Fact]
    public async Task Task_progress_only_goes_up()
    {
        var work = await Create(ProjectManagement, CentralProject, "المخططات", Architecture);
        await Close(ProjectManagement, work.Id);
        await Refer(ProjectManagement, CentralProject);
        var task = ReportTask(CentralProject);
        await UploadReport(QualityHead, task.Id);   // منجزة 100%

        await Assert.ThrowsAsync<InvalidOperationException>(() => Progress(QualityHead, task.Id, StudyTaskStatus.InProgress, 50));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Progress(QualityHead, task.Id, StudyTaskStatus.NotStarted, 0));
    }

    [Fact]
    public async Task End_dates_change_with_a_reason_and_are_kept_in_the_history()
    {
        var stage = await Create(ProjectManagement, CentralProject, "المخططات", Architecture);
        var newEnd = DateTime.Today.AddMonths(4);

        var project = await ChangeProjectEnd(ProjectManagement, newEnd, "تأخر تسليم الرفع المساحي");
        Assert.Equal(newEnd, project.PlannedEndDate);
        Assert.True(project.CanChangeEndDate);
        var change = Assert.Single(project.EndDateHistory);
        Assert.Equal("تأخر تسليم الرفع المساحي", change.Reason);
        Assert.True(_db.Notifications.Any(n => n.UserId == BranchHead && n.Title.Contains("تاريخ نهاية")));

        await Assert.ThrowsAsync<InvalidOperationException>(() => ChangeProjectEnd(ProjectManagement, newEnd, "نفسه"));                   // لم يتغيّر
        await Assert.ThrowsAsync<InvalidOperationException>(() => ChangeProjectEnd(ProjectManagement, DateTime.Today.AddDays(-1), "قبل البداية"));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ChangeProjectEnd(CoordinationHead, newEnd.AddDays(1), "التنسيق لا يدير المركزي"));

        var kit = Kit(ProjectManagement);
        var changedStage = await new ChangeStudyStageEndDateCommandHandler(new StudyStageService(_db), new StudyProjectService(_db), kit, Support(kit))
            .Handle(new ChangeStudyStageEndDateCommand(stage.Id, new StudyEndDateFormDto { EndDate = DateTime.Today.AddMonths(2), Reason = "إضافة واجهات" }), default);
        Assert.Equal(DateTime.Today.AddMonths(2), changedStage.PlannedEndDate);
        Assert.Equal(2, _db.StudyEndDateChanges.Count());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ChangeStudyStageEndDateCommandHandler(new StudyStageService(_db), new StudyProjectService(_db), kit, Support(kit))
            .Handle(new ChangeStudyStageEndDateCommand(DocumentStage, new StudyEndDateFormDto { EndDate = DateTime.Today, Reason = "مستند" }), default));
    }

    [Fact]
    public async Task A_handed_over_project_reopens_as_v2_for_the_departments_then_quality_only()
    {
        GrantReopen(ProjectManagement);
        var work = await Create(ProjectManagement, CentralProject, "المخططات", Architecture);
        await Close(ProjectManagement, work.Id);
        // سُلِّم الإصدار الأول (بعد الجدول والطباعة والأرشفة والتسليم)
        var handedOver = _db.StudyProjects.Single(p => p.Id == CentralProject);
        handedOver.Status = StudyProjectStatus.Completed;
        handedOver.QualityPhase = StudyQualityPhase.Archived;
        handedOver.ActualEndDate = DateTime.Today;
        handedOver.Version = 1;
        _db.SaveChanges();
        _db.ChangeTracker.Clear();

        Assert.True((await Detail(ProjectManagement, CentralProject)).CanReopen);
        Assert.False((await Detail(QualityHead, CentralProject)).CanReopen);   // بلا الصلاحية
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Reopen(QualityHead, "سبب"));

        var reopened = await Reopen(ProjectManagement, "ملاحظات الجهة المستفيدة على الواجهات");
        Assert.Equal(2, reopened.Version);
        Assert.Equal("V2", reopened.VersionLabel);
        Assert.Equal((int)StudyProjectStatus.Running, reopened.Status);
        Assert.Equal((int)StudyQualityPhase.Execution, reopened.QualityPhase);
        Assert.Null(reopened.ActualEndDate);
        Assert.Equal("ملاحظات الجهة المستفيدة على الواجهات", Assert.Single(reopened.VersionHistory).Reason);
        Assert.True(_db.Notifications.Any(n => n.UserId == BranchHead && n.Title == "أُعيد فتح مشروع دراسات"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reopen(ProjectManagement, "مرة ثانية"));   // ليس مكتملاً

        // مرحلة عمل جديدة للأقسام، ثم ضبط الجودة وتوقيع رئيس الفرع يكملان الإصدار بلا جدول ولا طباعة ولا تسليم
        var revision = await Create(ProjectManagement, CentralProject, "تعديل الواجهات", Architecture);
        await Close(ProjectManagement, revision.Id);
        await Refer(ProjectManagement, CentralProject);
        await UploadReport(QualityHead, ReportTask(CentralProject).Id);
        await Close(QualityHead, ReportStage(CentralProject).Id);
        var done = await ApproveFully(CentralProject);
        Assert.Equal((int)StudyProjectStatus.Completed, done.Status);
        Assert.Equal((int)StudyQualityPhase.Archived, done.QualityPhase);
        Assert.Equal(DateTime.Today, done.ActualEndDate);
        Assert.NotNull(_db.StudyProjectRevisions.Single(r => r.ProjectId == CentralProject && r.Version == 2).CompletedAt);
        Assert.False(_db.StudyApprovals.Any(a => a.ScheduleProjectId == CentralProject));   // لا تواقيع جدول جديدة
    }

    [Fact]
    public void Deadline_notices_come_14_then_3_days_before_the_end()
    {
        var today = new DateTime(2026, 12, 20);
        Assert.Equal(StudyProjectReminders.EndNotice.None, StudyProjectReminders.DueEndNotice(today.AddDays(15), today, null, null));
        Assert.Equal(StudyProjectReminders.EndNotice.First, StudyProjectReminders.DueEndNotice(today.AddDays(14), today, null, null));
        Assert.Equal(StudyProjectReminders.EndNotice.None, StudyProjectReminders.DueEndNotice(today.AddDays(10), today, today, null));
        Assert.Equal(StudyProjectReminders.EndNotice.Last, StudyProjectReminders.DueEndNotice(today.AddDays(3), today, today, null));
        Assert.Equal(StudyProjectReminders.EndNotice.Last, StudyProjectReminders.DueEndNotice(today, today, null, null));   // بلا الأول: الأخير وحده
        Assert.Equal(StudyProjectReminders.EndNotice.None, StudyProjectReminders.DueEndNotice(today.AddDays(2), today, today, today));
        Assert.Equal(StudyProjectReminders.EndNotice.None, StudyProjectReminders.DueEndNotice(today.AddDays(-1), today, null, null));   // فات الموعد
    }

    [Fact]
    public async Task The_reminders_tell_the_branch_head_of_the_end_and_of_80_percent_once()
    {
        var work = await Create(ProjectManagement, CentralProject, "المخططات", Architecture);
        await Close(ProjectManagement, work.Id);   // مرحلة العمل الوحيدة مغلقة = 100%
        var project = _db.StudyProjects.Single(p => p.Id == CentralProject);
        project.PlannedEndDate = DateTime.Today.AddDays(10);
        _db.StudyProjects.Where(p => p.Id == RegionalProject).ToList().ForEach(p => p.PlannedEndDate = DateTime.Today.AddYears(1));
        _db.SaveChanges();

        var reminders = new StudyProjectReminders(new StudyProjectService(_db), new UserPermissionService(_db), new NotificationService(_db, new SilentPusher()));
        await reminders.RunAsync(DateTime.Now);
        var forHead = _db.Notifications.Where(n => n.UserId == BranchHead && n.Type == NotificationType.StudyProjectProgress).ToList();
        Assert.Equal(2, forHead.Count);   // اقتراب النهاية + بلوغ 80%
        Assert.True(_db.Notifications.Any(n => n.UserId == Follower));
        Assert.True(_db.Notifications.Any(n => n.UserId == ProjectManagement));   // منسق المشروع

        var count = _db.Notifications.Count();
        await reminders.RunAsync(DateTime.Now);
        Assert.Equal(count, _db.Notifications.Count());   // مرة واحدة

        _db.ChangeTracker.Clear();
        _db.StudyProjects.Single(p => p.Id == CentralProject).PlannedEndDate = DateTime.Today.AddDays(2);
        _db.SaveChanges();
        await reminders.RunAsync(DateTime.Now);
        Assert.Equal(count + 3, _db.Notifications.Count());   // الإشعار الأخير لرئيس الفرع والمتابع والمنسق
    }

    [Fact]
    public async Task V2_counts_weights_and_progress_from_its_own_stages_only()
    {
        GrantReopen(ProjectManagement);
        for (var i = 1; i <= 5; i++) await Close(ProjectManagement, (await Create(ProjectManagement, CentralProject, $"مرحلة {i}", Architecture)).Id);   // 100%
        Assert.True((await Detail(ProjectManagement, CentralProject)).CanReferToQuality);
        HandOver();

        // إعادة الفتح: 0% ولا إحالة قبل عمل جديد
        var reopened = await Reopen(ProjectManagement, "ملاحظات الجهة");
        Assert.Equal(0, reopened.Progress);
        Assert.False(reopened.CanReferToQuality);
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => Refer(ProjectManagement, CentralProject));
        Assert.Contains("V2", refused.Message);

        // مرحلة جديدة بوزن حقيقي رغم اكتمال أوزان V1
        var added = await Create(ProjectManagement, CentralProject, "تعديل الواجهات", Architecture);
        Assert.Equal(2, added.ProjectVersion);
        Assert.Equal(20, added.Weight);
        var open = await Detail(ProjectManagement, CentralProject);
        Assert.Equal(0, open.Progress);
        Assert.False(open.CanReferToQuality);
        Assert.Contains("أغلق", (await Assert.ThrowsAsync<InvalidOperationException>(() => Refer(ProjectManagement, CentralProject))).Message);
        await Update(ProjectManagement, added.Id, new StudyStageFormDto { ProjectId = CentralProject, Name = added.Name, Weight = 90, ResponsibleDepartmentId = Architecture });
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(ProjectManagement, CentralProject, "زائدة", Architecture));   // 90 + 20

        // القائمة والتذكيرات بالقاعدة نفسها
        var (items, _) = await new StudyProjectService(_db).SearchAsync(new StudyDocumentFilterDto(), 5, 1, 50);
        Assert.Equal(0, items.Single(p => p.Id == CentralProject).Progress);
        Assert.Equal(0, (await new StudyProjectService(_db).GetReminderRowsAsync()).Single(p => p.Id == CentralProject).Progress);

        // إعادة فتح مرحلة V1 تنقلها إلى V2: يُرفض ما يتجاوز سقفه، ويُقبل بعد التخفيض
        var last = _db.ProjectStages.AsNoTracking().Single(s => s.ProjectId == CentralProject && s.Name == "مرحلة 5");
        Assert.Contains("المتاح", (await Assert.ThrowsAsync<InvalidOperationException>(() => ReopenStage(ProjectManagement, last.Id))).Message);
        _db.ChangeTracker.Clear();
        await Update(ProjectManagement, added.Id, new StudyStageFormDto { ProjectId = CentralProject, Name = added.Name, Weight = 80, ResponsibleDepartmentId = Architecture });
        Assert.Equal(2, (await ReopenStage(ProjectManagement, last.Id)).ProjectVersion);
        await Close(ProjectManagement, last.Id);
        Assert.Equal(20, (await Detail(ProjectManagement, CentralProject)).Progress);   // 20 من 100
        await Close(ProjectManagement, added.Id);

        var ready = await Detail(ProjectManagement, CentralProject);
        Assert.Equal(100, ready.Progress);
        Assert.True(ready.CanReferToQuality);
        await Refer(ProjectManagement, CentralProject);
        Assert.Equal(2, ReportStage(CentralProject).ProjectVersion);
    }

    [Fact]
    public async Task A_v1_stage_reopened_in_v2_is_enough_to_refer()
    {
        GrantReopen(ProjectManagement);
        var work = await Create(ProjectManagement, CentralProject, "المخططات", Architecture);
        await Close(ProjectManagement, work.Id);
        await Refer(ProjectManagement, CentralProject);   // مرحلة التقرير من V1
        await UploadReport(QualityHead, ReportTask(CentralProject).Id);
        await Close(QualityHead, ReportStage(CentralProject).Id);
        HandOver();
        await Reopen(ProjectManagement, "تصحيح");

        await ReopenStage(ProjectManagement, work.Id);
        Assert.False((await Detail(ProjectManagement, CentralProject)).CanReferToQuality);
        await Close(ProjectManagement, work.Id);
        Assert.True((await Detail(ProjectManagement, CentralProject)).CanReferToQuality);
        await Refer(ProjectManagement, CentralProject);
        var report = ReportStage(CentralProject);
        Assert.Equal((2, 0m), (report.ProjectVersion, report.Weight));   // مرحلة التقرير نفسها انتقلت إلى V2
    }

    [Fact]
    public async Task The_chain_carries_the_project_version()
    {
        GrantReopen(ProjectManagement);
        HandOver();
        var requestId = _db.StudyProjects.AsNoTracking().Single(p => p.Id == CentralProject).RequestId;
        Assert.Equal(1, (await new StudyRequestService(_db).GetChainAsync(requestId)).ProjectVersion);
        Assert.Equal(2, (await Reopen(ProjectManagement, "تصحيح")).Chain!.ProjectVersion);
    }

    /// <summary>سُلِّم الإصدار الحالي (بعد الجدول والطباعة والأرشفة والتسليم)</summary>
    private void HandOver()
    {
        _db.ChangeTracker.Clear();
        var project = _db.StudyProjects.Single(p => p.Id == CentralProject);
        project.Status = StudyProjectStatus.Completed;
        project.QualityPhase = StudyQualityPhase.Archived;
        project.ActualEndDate = DateTime.Today;
        _db.SaveChanges();
        _db.ChangeTracker.Clear();
    }

    private async Task<ProjectStageDto> ReopenStage(int user, int stageId)
    {
        var kit = Kit(user);
        return await new ReopenStudyStageCommandHandler(new StudyStageService(_db), kit, Support(kit)).Handle(new ReopenStudyStageCommand(stageId), default);
    }

    private void GrantReopen(int role)
    {
        var permission = new Permission { Id = 900, Name = StudyPermissions.ReopenProject };
        _db.Permissions.Add(permission);
        _db.RolePermissions.Add(new RolePermission { RoleId = role, PermissionId = permission.Id });
        _db.SaveChanges();
    }

    private async Task<StudyProjectDto> Reopen(int user, string reason)
    {
        var kit = Kit(user);
        return await new ReopenStudyProjectCommandHandler(new StudyProjectService(_db), kit, ProjectSupport(kit), TestDecider.Supervision(_db))
            .Handle(new ReopenStudyProjectCommand(CentralProject, new StudyProjectReopenDto { Reason = reason, PlannedEndDate = DateTime.Today.AddMonths(2) }), default);
    }

    private async Task<StudyProjectDto> ChangeProjectEnd(int user, DateTime end, string reason)
    {
        var kit = Kit(user);
        return await new ChangeStudyProjectEndDateCommandHandler(new StudyProjectService(_db), kit, ProjectSupport(kit))
            .Handle(new ChangeStudyProjectEndDateCommand(CentralProject, new StudyEndDateFormDto { EndDate = end, Reason = reason }), default);
    }
}
