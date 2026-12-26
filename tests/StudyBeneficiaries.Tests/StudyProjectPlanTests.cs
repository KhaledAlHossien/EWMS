using System.Security.Claims;
using System.Text;
using Application.Common;
using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Archives;
using Application.Features.CentralStudies.Archives.Commands.Confirm;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.Projects.Commands.ApproveQuality;
using Application.Features.CentralStudies.Projects.Commands.ApproveQualityAsBranchHead;
using Application.Features.CentralStudies.Projects.Commands.ReferToQuality;
using Application.Features.CentralStudies.Projects.Commands.ReturnFromQuality;
using Application.Features.CentralStudies.Projects.Commands.ReturnQualityAsBranchHead;
using Application.Features.CentralStudies.QualityReports;
using Application.Features.CentralStudies.QualityReports.Commands.Upload;
using Application.Features.CentralStudies.Stages;
using Application.Features.CentralStudies.Stages.Commands.Close;
using Application.Features.CentralStudies.Stages.Commands.Create;
using Application.Features.CentralStudies.Stages.Commands.Delete;
using Application.Features.CentralStudies.Stages.Commands.Update;
using Application.Features.CentralStudies.Tasks.Commands.Delete;
using Application.Features.CentralStudies.Tasks.Commands.UpdateProgress;
using Application.Helper.Profiles;
using Application.Interfaces.Common;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using AutoMapper;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Identity;
using Domain.Entities.Notifications;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Files;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Infrastructure.Persistence.Repositories.Identity;
using Infrastructure.Persistence.Repositories.Notifications;
using Infrastructure.Persistence.Repositories.Organization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// خطة المشروع بلا أنواع مراحل (قرار المستخدم 2026-12-01): مشروع الفرع الجغرافي يديره التنسيق والارتباط وحده،
/// ومشروع المركزية لا يديره التنسيق؛ مراحل المستندات لا تُعدَّل ولا تدخل في نسبة الإنجاز.
/// وخطوة ضبط الجودة الإلزامية: إحالة ← مراحل الجودة لقسمه وحده ← اعتماد بتوقيع أو إعادة بسبب ← الجدول الزمني لتنفيذ المشروع ← الطباعة والأرشفة ← التسليم.
/// </summary>
public sealed partial class StudyProjectPlanTests : IDisposable
{
    private const int CoordinationHead = 21;
    private const int ProjectManagement = 22;
    private const int Admin = 25;
    private const int QualityHead = 26;
    private const int Planner = 27;
    private const int Archivist = 29;
    private const int BranchHead = 33;
    private const int QualityDepartment = 32;
    private const int Coordination = 18;
    private const int Management = 30;
    private const int Architecture = 31;
    private const int CentralProject = 1;
    private const int RegionalProject = 2;
    private const int DocumentStage = 100;
    private const int Follower = 40;

    private static readonly string[] StagePermissions =
        ["CreateStudyStage", "EditStudyStage", "DeleteStudyStage", "CloseStudyStage", "ViewStudyProjects", "EditStudyProject", "CreateStudyTask"];

    private readonly string _root = Path.Combine(Path.GetTempPath(), "ewms-plan-tests", Guid.NewGuid().ToString("N"));
    private readonly FileStore _files;
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF\n");
    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<CentralStudiesProfile>(), NullLoggerFactory.Instance).CreateMapper();

    public StudyProjectPlanTests()
    {
        _files = new FileStore(new FileStorageSettings(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["FileStorage:Root"] = _root }).Build()));
        _db.Branches.Add(new Branch { Id = 5, Name = "الدراسات" });
        _db.Departments.AddRange(
            new Department { Id = Coordination, BranchId = 5, Name = "التنسيق والارتباط" },
            new Department { Id = Management, BranchId = 5, Name = "إدارة المشاريع" },
            new Department { Id = Architecture, BranchId = 5, Name = "المعماري" },
            new Department { Id = QualityDepartment, BranchId = 5, Name = "ضبط الجودة" });
        var names = StagePermissions.Prepend("SignStudyAsCoordination").Append("SignStudyAsQualityControl").Append(StudyPermissions.UploadSchedule)
            .Append(StudyPermissions.ArchiveDrawings).Append(StudyPermissions.UpdateTaskProgress).Append("DeleteStudyTask").Append("SignStudyAsBranchHead").Append(StudyPermissions.FollowProjects).ToArray();
        for (var i = 0; i < names.Length; i++) _db.Permissions.Add(new Permission { Id = i + 1, Name = names[i] });
        AddUser(CoordinationHead, Coordination, "رئيس التنسيق",
            names.Where(n => n is not "SignStudyAsQualityControl" and not StudyPermissions.UploadSchedule and not StudyPermissions.ArchiveDrawings
                and not StudyPermissions.UpdateTaskProgress and not "DeleteStudyTask" and not "SignStudyAsBranchHead"
                and not StudyPermissions.FollowProjects));
        AddUser(Archivist, Management, "مكتب الطباعة والأرشفة", [StudyPermissions.ArchiveDrawings]);
        AddUser(Planner, Management, "التخطيط", ["ViewStudyProjects", StudyPermissions.UploadSchedule]);
        AddUser(QualityHead, QualityDepartment, "رئيس ضبط الجودة", StagePermissions.Append("SignStudyAsQualityControl")
            .Append(StudyPermissions.UpdateTaskProgress).Append("DeleteStudyTask"));
        AddUser(ProjectManagement, Management, "مدير التخطيط", StagePermissions);
        AddUser(Admin, null, "المدير", [], "SuperAdmin");
        AddUser(BranchHead, Management, "رئيس الفرع", ["ViewStudyProjects", "SignStudyAsBranchHead"]);
        AddUser(Follower, Management, "متابع إدارة المشاريع", ["ViewStudyProjects", StudyPermissions.FollowProjects]);

        _db.StudyBranches.AddRange(
            new StudyBranch { Id = 1, BranchId = 5, Code = 0, Name = "المركزية", Track = StudyTrack.Full, IsActive = true },
            new StudyBranch { Id = 2, BranchId = 5, Code = 3, Name = "الوسطى", Track = StudyTrack.Coordination, IsActive = true });
        AddProject(CentralProject, studyBranchId: 1, manager: ProjectManagement);
        AddProject(RegionalProject, studyBranchId: 2, manager: CoordinationHead);
        _db.ProjectStages.Add(new ProjectStage
        {
            Id = DocumentStage,
            ProjectId = CentralProject,
            Name = StudyRules.Name(StudyLinkedDocument.Request),
            LinkedDocument = StudyLinkedDocument.Request,
            SortOrder = 1,
            Status = StudyStageStatus.Closed
        });
        _db.SaveChanges();
    }

    [Fact]
    public void The_track_decides_who_manages_the_plan()
    {
        var coordination = new HashSet<int> { Coordination };
        Assert.True(StudyRules.CanManagePlan(ViewerIn(Coordination), StudyTrack.Coordination, coordination));
        Assert.False(StudyRules.CanManagePlan(ViewerIn(Coordination), StudyTrack.Full, coordination));
        Assert.False(StudyRules.CanManagePlan(ViewerIn(Management), StudyTrack.Coordination, coordination));
        Assert.True(StudyRules.CanManagePlan(ViewerIn(Management), StudyTrack.Full, coordination));
        Assert.False(StudyRules.CanManagePlan(ViewerIn(null), StudyTrack.Coordination, coordination));
        Assert.True(StudyRules.CanManagePlan(ViewerIn(null), StudyTrack.Full, coordination));
        var admin = new Viewer(new User { RoleId = 1, Role = new Role { Name = "SuperAdmin" }, FullName = "a", Email = "a@x.invalid", PasswordHash = "x" }, new HashSet<string>());
        Assert.True(StudyRules.CanManagePlan(admin, StudyTrack.Coordination, coordination));
        Assert.True(StudyRules.CanManagePlan(admin, StudyTrack.Full, coordination));
    }

    [Fact]
    public void A_whole_department_task_reaches_the_employees_of_its_offices()
    {
        // موظف في مكتب 5 من القسم 1، بلا صلاحية رؤية أو بصلاحية رؤية مكتبه
        Viewer In(params string[] permissions) => new(new User
        {
            Id = 90,
            RoleId = 90,
            Role = new Role { Name = "Emp" },
            DepartmentId = 1,
            OfficeId = 5,
            FullName = "e",
            Email = "e@x.invalid",
            PasswordHash = "x"
        }, permissions.ToHashSet());
        var departmentTask = new StageTask { TargetType = StudyTaskTarget.Department, DepartmentId = 1, Stage = new ProjectStage(), Assignee = new User { RoleId = 1, FullName = "a", Email = "a@x.invalid", PasswordHash = "x" } };   // تُقرأ ملاحتها في الشرط خارج SQL
        var otherDepartment = new StageTask { TargetType = StudyTaskTarget.Department, DepartmentId = 2, Stage = new ProjectStage(), Assignee = new User { RoleId = 1, FullName = "a", Email = "a@x.invalid", PasswordHash = "x" } };

        foreach (var viewer in new[] { In(), In(StudyPermissions.ViewOfficeTasks) })
        {
            Assert.True(StudyStageSupport.IsTarget(viewer, departmentTask));
            Assert.False(StudyStageSupport.IsTarget(viewer, otherDepartment));
            var visible = ProjectScope.For(viewer, managerUserId: 1).TaskFilter()!.Compile();
            Assert.True(visible(departmentTask));
            Assert.False(visible(otherDepartment));
        }
    }

    [Fact]
    public void Coordination_does_not_issue_the_assignment_of_a_central_study()
    {
        var coordination = new HashSet<int> { Coordination };
        Assert.False(StudyRules.CanIssueCentralDocument(ViewerIn(Coordination), StudyTrack.Full, coordination));
        Assert.True(StudyRules.CanIssueCentralDocument(ViewerIn(Management), StudyTrack.Full, coordination));
        Assert.True(StudyRules.CanIssueCentralDocument(ViewerIn(null), StudyTrack.Full, coordination));
        Assert.True(StudyRules.CanIssueCentralDocument(ViewerIn(Coordination), StudyTrack.Coordination, coordination));
        Assert.True(StudyRules.CanIssueCentralDocument(ViewerIn(Management), StudyTrack.Coordination, coordination));
        var admin = new Viewer(new User { RoleId = 1, Role = new Role { Name = "SuperAdmin" }, FullName = "a", Email = "a@x.invalid", PasswordHash = "x" }, new HashSet<string>());
        Assert.True(StudyRules.CanIssueCentralDocument(admin, StudyTrack.Full, coordination));
    }

    [Fact]
    public async Task Only_coordination_adds_stages_to_a_regional_project_and_they_are_its_own()
    {
        var stage = await Create(CoordinationHead, RegionalProject, "متابعة الدراسة لدى الفرع");
        Assert.Equal(Coordination, stage.ResponsibleDepartmentId);   // يُملأ تلقائياً
        Assert.Equal(0, stage.LinkedDocument);
        Assert.Equal("متابعة الدراسة لدى الفرع", stage.Name);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Create(ProjectManagement, RegionalProject, "مرحلة من الإدارة"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(CoordinationHead, RegionalProject, "لقسم آخر", Architecture));
        Assert.Equal(Architecture, (await Create(Admin, CentralProject, "للمدير", Architecture)).ResponsibleDepartmentId);
    }

    [Fact]
    public async Task Coordination_does_not_manage_a_central_project()
    {
        var stage = await Create(ProjectManagement, CentralProject, "المخططات المعمارية", Architecture);
        Assert.Equal(Architecture, stage.ResponsibleDepartmentId);
        Assert.Equal(2, stage.SortOrder);   // بعد مرحلة المستند

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Create(CoordinationHead, CentralProject, "من التنسيق"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(ProjectManagement, CentralProject, "للتنسيق", Coordination));
        // الاسم فريد في المشروع (ومنه أسماء مراحل المستندات)
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(ProjectManagement, CentralProject, " المخططات المعمارية "));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(ProjectManagement, CentralProject, StudyRules.Name(StudyLinkedDocument.Request)));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await Update(CoordinationHead, stage.Id, new StudyStageFormDto { Name = "تعديل", Weight = 10 }));
        var renamed = await Update(ProjectManagement, stage.Id, new StudyStageFormDto { Name = "المعماري", Weight = 10, ResponsibleDepartmentId = Architecture });
        Assert.Equal("المعماري", renamed.Name);
    }

    [Fact]
    public async Task A_document_stage_is_read_only()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await Update(ProjectManagement, DocumentStage, new StudyStageFormDto { Name = "اسم آخر", Weight = 10 }));
        var kit = Kit(ProjectManagement);
        var stages = new StudyStageService(_db);
        var delete = new DeleteStudyStageCommandHandler(stages, kit, Support(kit));
        await Assert.ThrowsAsync<InvalidOperationException>(() => delete.Handle(new DeleteStudyStageCommand(DocumentStage), default));
    }

    [Fact]
    public void Document_stages_count_neither_in_progress_nor_in_completion()
    {
        var documents = StudyRules.DocumentStages.Select(d => new ProjectStage { LinkedDocument = d, Status = StudyStageStatus.Closed, Weight = 25 }).ToList();
        Assert.Equal(0, StudyRules.ProjectProgress(documents, 1));
        Assert.False(StudyRules.ReadyForCompletion(documents.Select(s => (s.LinkedDocument, s.Status)).ToList()));

        var work = new ProjectStage { Status = StudyStageStatus.Closed, Weight = 40 };
        var open = new ProjectStage { Status = StudyStageStatus.NotStarted, Weight = 60 };
        Assert.Equal(40, StudyRules.ProjectProgress([.. documents, work, open], 1));
        Assert.False(StudyRules.ReadyForCompletion([.. documents.Concat([work, open]).Select(s => (s.LinkedDocument, s.Status))]));
        Assert.True(StudyRules.ReadyForCompletion([.. documents.Concat([work]).Select(s => (s.LinkedDocument, s.Status))]));
        Assert.Equal([StudyLinkedDocument.Request, StudyLinkedDocument.Assignment, StudyLinkedDocument.Response,
            StudyLinkedDocument.Diwan, StudyLinkedDocument.StartOrder], StudyRules.DocumentStages);
    }

    [Fact]
    public void Stage_buttons_follow_the_plan_rule()
    {
        var viewer = new Viewer(new User { RoleId = 1, BranchId = 5, DepartmentId = Management, FullName = "u", Email = "u@x.invalid", PasswordHash = "x" },
            StagePermissions.Append("CreateStudyTask").ToHashSet());
        var dto = new StudyProjectDto
        {
            Status = (int)StudyProjectStatus.Running,
            BranchId = 5,
            Track = (int)StudyTrack.Coordination,
            QualityPhase = (int)StudyQualityPhase.Execution,
            Stages = [new ProjectStageDto { Status = (int)StudyStageStatus.NotStarted, ResponsibleDepartmentId = Management }]
        };
        StudyProjectSupport.ApplyFlags(dto, viewer, new StudyRules.PlanAccess(false, false));
        Assert.False(dto.CanAddStage || dto.CanEditStages || dto.CanDeleteStages || dto.CanCloseStages || dto.Stages[0].CanAddTask);

        StudyProjectSupport.ApplyFlags(dto, viewer, new StudyRules.PlanAccess(true, false));
        Assert.True(dto.CanAddStage && dto.CanEditStages && dto.CanDeleteStages && dto.CanCloseStages && dto.Stages[0].CanAddTask);
    }

    [Fact]
    public void Quality_control_manages_only_its_own_stages()
    {
        var coordination = new HashSet<int> { Coordination };
        var quality = new HashSet<int> { QualityDepartment };
        Assert.Equal(new StudyRules.PlanAccess(false, true), StudyRules.PlanAccessOf(ViewerIn(QualityDepartment), StudyTrack.Full, coordination, quality));
        Assert.Equal(new StudyRules.PlanAccess(true, false), StudyRules.PlanAccessOf(ViewerIn(Management), StudyTrack.Full, coordination, quality));
        Assert.Equal(new StudyRules.PlanAccess(true, false), StudyRules.PlanAccessOf(ViewerIn(Coordination), StudyTrack.Coordination, coordination, quality));

        var work = new StudyRules.PlanAccess(true, false);
        Assert.True(StudyRules.CanManageStage(work, StudyQualityPhase.Execution, qualityStage: false));
        Assert.False(StudyRules.CanManageStage(work, StudyQualityPhase.QualityControl, qualityStage: false));
        Assert.False(StudyRules.CanManageStage(work, StudyQualityPhase.QualityControl, qualityStage: true));
        var qc = new StudyRules.PlanAccess(false, true);
        Assert.True(StudyRules.CanManageStage(qc, StudyQualityPhase.QualityControl, qualityStage: true));
        Assert.False(StudyRules.CanManageStage(qc, StudyQualityPhase.Execution, qualityStage: true));
        Assert.False(StudyRules.CanManageStage(new(true, true), StudyQualityPhase.QualityApproved, qualityStage: false));
        Assert.False(StudyRules.CanManageStage(new(true, true), StudyQualityPhase.QualityApproved, qualityStage: true));
    }

    [Fact]
    public async Task The_quality_step_is_mandatory_and_belongs_to_quality_control()
    {
        // عمل الأقسام: مرحلة عمل واحدة، وضبط الجودة لا يدير مراحل العمل
        var work = await Create(ProjectManagement, CentralProject, "المخططات المعمارية", Architecture);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Create(QualityHead, CentralProject, "من الجودة"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(ProjectManagement, CentralProject, "للجودة", QualityDepartment));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ConfirmArchive(Archivist, CentralProject));   // الجودة إلزامية
        await Assert.ThrowsAsync<InvalidOperationException>(() => Refer(ProjectManagement, CentralProject));              // مرحلة العمل مفتوحة
        await Close(ProjectManagement, work.Id);

        // الإحالة لمن يدير مراحل العمل فقط
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Refer(CoordinationHead, CentralProject));
        var referred = await Refer(ProjectManagement, CentralProject);
        Assert.Equal((int)StudyQualityPhase.QualityControl, referred.QualityPhase);
        Assert.Contains(referred.Departments, d => d.DepartmentId == QualityDepartment);   // مشارك لإسناد مهامه
        Assert.False(referred.CanAddStage);   // لإدارة المشاريع
        Assert.True(_db.Notifications.Any(n => n.UserId == QualityHead));

        // عند ضبط الجودة: مراحل العمل مقفلة، والجودة وحدها تضيف مراحلها
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Create(ProjectManagement, CentralProject, "مرحلة عمل متأخرة"));
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await Update(ProjectManagement, work.Id, new StudyStageFormDto { Name = "تعديل", Weight = 10, ResponsibleDepartmentId = Architecture }));
        var check = await Create(QualityHead, CentralProject, "تدقيق المخططات");
        Assert.True(check.IsQualityControl);
        Assert.Equal(QualityDepartment, check.ResponsibleDepartmentId);
        Assert.True(check.CanAddTask);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Approve(QualityHead, CentralProject));   // مرحلتها مفتوحة
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Approve(ProjectManagement, CentralProject));

        // إعادة بسبب: تعود الأقسام، ومرحلة العمل الجديدة تسبق مراحل الجودة
        var returned = await Return(QualityHead, CentralProject, "تنقص جداول الكميات");
        Assert.Equal((int)StudyQualityPhase.Execution, returned.QualityPhase);
        Assert.Equal("تنقص جداول الكميات", returned.QualityReturnReason);
        var fix = await Create(ProjectManagement, CentralProject, "جداول الكميات");
        Assert.True(fix.SortOrder < _db.ProjectStages.Single(s => s.Id == check.Id).SortOrder);
        await Close(ProjectManagement, fix.Id);

        // إحالة ثانية ← إغلاق مرحلة الجودة ورفع التقرير وإغلاق مرحلته ← اعتماد ← الجدول الزمني لتنفيذ المشروع ← الطباعة والأرشفة
        await Refer(ProjectManagement, CentralProject);
        await Close(QualityHead, check.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Approve(QualityHead, CentralProject));   // التقرير إلزامي
        await UploadReport(QualityHead, ReportTask(CentralProject).Id);
        await Close(QualityHead, ReportStage(CentralProject).Id);
        var pending = await Approve(QualityHead, CentralProject);
        // اعتماد الجودة ينتظر توقيع رئيس الفرع (2026-12-12): الخطوة 2، ومراحله مقفلة، ولا قرار ثانٍ للجودة
        Assert.Equal((int)StudyQualityPhase.QualityControl, pending.QualityPhase);
        Assert.Equal("اعتمده ضبط الجودة — بانتظار توقيع رئيس الفرع", pending.QualityPhaseName);
        Assert.False(pending.CanAddStage || pending.CanApproveQuality || pending.CanReturnFromQuality);
        Assert.False(pending.CanApproveQualityAsBranchHead);
        Assert.False(_db.Notifications.Any(n => n.UserId == Planner));
        Assert.True(_db.Notifications.Any(n => n.UserId == BranchHead && n.Type == Domain.Enums.Notifications.NotificationType.StudyApprovalRequested));
        Assert.True((await Detail(BranchHead, CentralProject)).CanApproveQualityAsBranchHead);
        var approved = await BranchHeadApprove(BranchHead, CentralProject);
        Assert.Equal((int)StudyQualityPhase.QualityApproved, approved.QualityPhase);
        Assert.Equal("رئيس ضبط الجودة", approved.QualityApprovedByName);
        Assert.NotNull(approved.QualityBranchHeadApprovedAt);
        Assert.Equal(2, approved.QualityApprovals.Count(a => a.Decision == (int)StudyDecision.Approved));
        Assert.False(approved.CanAddStage);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(QualityHead, CentralProject, "بعد الاعتماد"));
        Assert.True(_db.Notifications.Any(n => n.UserId == Planner));   // يُنتظر منه الجدول الزمني لتنفيذ المشروع

        // الجدول الزمني لتنفيذ المشروع خطوة إلزامية بعد الجودة (تُختبر خطوتها كاملة في StudyScheduleStepTests)
        await Assert.ThrowsAsync<InvalidOperationException>(() => ConfirmArchive(Archivist, CentralProject));
        var central = _db.StudyProjects.Single(p => p.Id == CentralProject);
        central.QualityPhase = StudyQualityPhase.ScheduleUploaded;   // أُكّد المخطط ووافقت عليه إدارة التصميم
        central.ScheduleApprovedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        var archived = await ConfirmArchive(Archivist, CentralProject);
        Assert.Equal((int)StudyQualityPhase.Archived, archived.QualityPhase);
        // تقرير ضبط الجودة المعتمد يظهر في الطباعة والأرشفة، ومكتبها يفتح ملفه
        Assert.NotNull(archived.QualityReport);
        Assert.Equal("رئيس ضبط الجودة", archived.QualityApprovedByName);
        var reportFile = await ReportFile(Archivist, archived.QualityReport!.Id);
        await using (reportFile.Content) Assert.Equal("application/pdf", reportFile.ContentType);
        // التسليم بتأكيد واحد (2026-12-10): لا سطور توقيع له
        Assert.False(_db.StudyApprovals.Any(a => a.ProjectId == CentralProject));
    }

    [Fact]
    public async Task Referral_creates_the_mandatory_report_stage_completed_only_by_a_pdf()
    {
        var work = await Create(ProjectManagement, CentralProject, "المخططات المعمارية", Architecture);
        await Close(ProjectManagement, work.Id);
        var referred = await Refer(ProjectManagement, CentralProject);

        // المرحلة الإلزامية آخر المراحل، لقسم الجودة، ومعها مهمة رفع التقرير مسندة إلى القسم
        var stage = ReportStage(CentralProject);
        var task = ReportTask(CentralProject);
        Assert.Equal(StudyQualityReportRules.StageName, stage.Name);
        Assert.True(stage.IsQualityControl);
        Assert.Equal(QualityDepartment, stage.ResponsibleDepartmentId);
        Assert.Equal(_db.ProjectStages.Where(s => s.ProjectId == CentralProject).Max(s => s.SortOrder), stage.SortOrder);
        Assert.Equal(StudyTaskTarget.Department, task.TargetType);
        Assert.Equal(QualityDepartment, task.DepartmentId);
        Assert.Contains(referred.Stages, s => s.IsQualityReport);
        Assert.False(referred.CanApproveQuality);

        // قسم الجودة يضيف مراحل غيرها
        var extra = await Create(QualityHead, CentralProject, "تدقيق الكميات");
        Assert.True(extra.SortOrder > stage.SortOrder);

        // لا حذف ولا تغيير اسم للمرحلة، ولا حذف للمهمة، ولا إنجاز يدوي ولا إغلاق دون تقرير
        await Assert.ThrowsAsync<InvalidOperationException>(() => DeleteStage(QualityHead, stage.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Update(QualityHead, stage.Id, new StudyStageFormDto { Name = "اسم آخر", Weight = 0, ResponsibleDepartmentId = QualityDepartment }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => DeleteTask(QualityHead, task.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Progress(QualityHead, task.Id, StudyTaskStatus.Done, 100));
        await Progress(QualityHead, task.Id, StudyTaskStatus.InProgress, 50);   // دون الإنجاز مسموح
        await Assert.ThrowsAsync<InvalidOperationException>(() => Close(QualityHead, stage.Id));

        // الرفع: PDF فقط، للمكلَّف، ويكمل المهمة
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => UploadReport(ProjectManagement, task.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => UploadReport(QualityHead, task.Id, Encoding.UTF8.GetBytes("ليس PDF")));
        var done = await UploadReport(QualityHead, task.Id);
        Assert.Equal((int)StudyTaskStatus.Done, done.Status);
        Assert.Equal(100, done.Progress);
        Assert.NotNull(done.QualityReport);
        Assert.True(done.CanUploadReport);
        Assert.False(done.CanDelete);
        var key = _db.StudyQualityReports.Single().StorageKey;
        await UploadReport(QualityHead, task.Id, name: "تقرير-معدل.pdf");   // استبدال في الجولة نفسها: سطر واحد
        Assert.Single(_db.StudyQualityReports);
        Assert.NotEqual(key, _db.StudyQualityReports.Single().StorageKey);

        await Close(QualityHead, stage.Id);
        await Close(QualityHead, extra.Id);
        Assert.True((await Detail(QualityHead, CentralProject)).CanApproveQuality);

        // إعادة ثم إحالة جديدة: تُفتح المرحلة نفسها آخر المراحل وتُصفَّر مهمتها، ويُطلب تقرير جديد
        await Return(QualityHead, CentralProject, "ملاحظات");
        var fix = await Create(ProjectManagement, CentralProject, "تصحيح");
        await Close(ProjectManagement, fix.Id);
        await Refer(ProjectManagement, CentralProject);
        stage = ReportStage(CentralProject);
        task = ReportTask(CentralProject);
        Assert.Single(_db.ProjectStages.Where(s => s.ProjectId == CentralProject && s.IsQualityReport));
        Assert.Equal(StudyStageStatus.NotStarted, stage.Status);
        Assert.Equal(_db.ProjectStages.Where(s => s.ProjectId == CentralProject).Max(s => s.SortOrder), stage.SortOrder);
        Assert.Equal(StudyTaskStatus.NotStarted, task.Status);
        Assert.Equal(0, task.Progress);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Close(QualityHead, stage.Id));
        await UploadReport(QualityHead, task.Id);
        Assert.Equal(2, _db.StudyQualityReports.Count());   // تقرير الجولة السابقة يبقى سجلاً
        await Close(QualityHead, stage.Id);
        var detail = await Detail(QualityHead, CentralProject);
        Assert.Equal(2, detail.QualityReports.Count);
        Assert.Single(detail.QualityReports, r => r.IsCurrent);
        Assert.Equal((int)StudyQualityPhase.QualityApproved, (await ApproveFully(CentralProject)).QualityPhase);
    }

    [Fact]
    public async Task Quality_may_return_the_project_before_uploading_the_report()
    {
        var work = await Create(ProjectManagement, CentralProject, "المخططات المعمارية", Architecture);
        await Close(ProjectManagement, work.Id);
        await Refer(ProjectManagement, CentralProject);
        var task = ReportTask(CentralProject);
        await Progress(QualityHead, task.Id, StudyTaskStatus.InProgress, 30);   // بدأ ولم يرفع

        // الإعادة لا تحتاج التقرير؛ والمرحلة الإلزامية تبقى مفتوحة ولا يُرفع فيها شيء خارج خطوة الجودة
        var returned = await Return(QualityHead, CentralProject, "تنقص المقاطع");
        Assert.Equal((int)StudyQualityPhase.Execution, returned.QualityPhase);
        await Assert.ThrowsAsync<InvalidOperationException>(() => UploadReport(QualityHead, task.Id));

        // عمل الأقسام يُدرج قبل مراحل الجودة ويُغلق رغم أن المرحلة الإلزامية مفتوحة، ثم تُحال من جديد
        var fix = await Create(ProjectManagement, CentralProject, "المقاطع");
        Assert.True(fix.SortOrder < ReportStage(CentralProject).SortOrder);
        await Close(ProjectManagement, fix.Id);
        Assert.True((await Detail(ProjectManagement, CentralProject)).CanReferToQuality);
        await Refer(ProjectManagement, CentralProject);

        // المرحلة نفسها (لا ثانية) آخر المراحل، ومهمتها من الصفر، والتقرير يُرفع في الجولة الجديدة فتُعتمد الجودة
        Assert.Single(_db.ProjectStages.Where(s => s.ProjectId == CentralProject && s.IsQualityReport));
        Assert.Equal(_db.ProjectStages.Where(s => s.ProjectId == CentralProject).Max(s => s.SortOrder), ReportStage(CentralProject).SortOrder);
        Assert.Equal(0, ReportTask(CentralProject).Progress);
        Assert.Empty(_db.StudyQualityReports);
        await UploadReport(QualityHead, task.Id);
        await Close(QualityHead, ReportStage(CentralProject).Id);
        Assert.Equal((int)StudyQualityPhase.QualityApproved, (await ApproveFully(CentralProject)).QualityPhase);
    }

    [Fact]
    public async Task The_branch_head_signs_the_quality_approval_or_returns_it_to_quality()
    {
        var work = await Create(ProjectManagement, CentralProject, "المخططات المعمارية", Architecture);
        await Close(ProjectManagement, work.Id);
        await Refer(ProjectManagement, CentralProject);
        await UploadReport(QualityHead, ReportTask(CentralProject).Id);
        await Close(QualityHead, ReportStage(CentralProject).Id);
        await Approve(QualityHead, CentralProject);

        // قبل توقيع رئيس الفرع: لا إدارة للمراحل ولا استبدال للتقرير ولا قرار ثانٍ للجودة
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(QualityHead, CentralProject, "مرحلة متأخرة"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Approve(QualityHead, CentralProject));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Return(QualityHead, CentralProject, "سبب"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => UploadReport(QualityHead, ReportTask(CentralProject).Id));
        // من لا يملك صفة رئيس الفرع لا يوقّع
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => BranchHeadApprove(QualityHead, CentralProject));

        // رفض رئيس الفرع: يعود إلى الجودة (الخطوة 2 بلا اعتماد) بسببه، فتُدار مراحلها من جديد
        var returned = await BranchHeadReturn(BranchHead, CentralProject, "تقرير الجودة لا يغطي الإنشائي");
        Assert.Equal((int)StudyQualityPhase.QualityControl, returned.QualityPhase);
        Assert.Null(returned.QualityApprovedAt);
        Assert.Equal("تقرير الجودة لا يغطي الإنشائي", returned.QualityBranchHeadReturnReason);
        Assert.True(_db.Notifications.Any(n => n.UserId == QualityHead && n.Message.Contains("تقرير الجودة لا يغطي الإنشائي")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => BranchHeadApprove(BranchHead, CentralProject));
        var extra = await Create(QualityHead, CentralProject, "تدقيق الإنشائي");
        Assert.True(extra.IsQualityControl);
        await Close(QualityHead, extra.Id);
        Assert.True((await Detail(QualityHead, CentralProject)).CanApproveQuality);

        // اعتماد ثانٍ = جولة سطور جديدة، ثم توقيع رئيس الفرع ينقله إلى الجدول الزمني لتنفيذ المشروع
        await Approve(QualityHead, CentralProject);
        Assert.Equal(2, _db.StudyApprovals.Count(a => a.QualityProjectId == CentralProject));
        Assert.Equal((int)StudyQualityPhase.QualityApproved, (await BranchHeadApprove(BranchHead, CentralProject)).QualityPhase);
        Assert.True(_db.StudyActivityLogs.Any(l => l.Title.Contains("بتوقيع رئيس الفرع")));
    }

    [Fact]
    public void The_report_stage_name_avoids_an_existing_stage()
    {
        Assert.Equal(StudyQualityReportRules.StageName, StudyQualityReportRules.UniqueName([new ProjectStage { Name = "أخرى" }]));
        Assert.Equal($"{StudyQualityReportRules.StageName} (إلزامية)",
            StudyQualityReportRules.UniqueName([new ProjectStage { Name = StudyQualityReportRules.StageName }]));
    }

    private ProjectStage ReportStage(int projectId) =>
        _db.ProjectStages.AsNoTracking().Single(s => s.ProjectId == projectId && s.IsQualityReport);

    private StageTask ReportTask(int projectId) =>
        _db.StageTasks.AsNoTracking().Single(t => t.Stage.ProjectId == projectId && t.IsQualityReport);

    private async Task<StageTaskDto> UploadReport(int user, int taskId, byte[]? data = null, string name = "تقرير.pdf")
    {
        var kit = Kit(user);
        return await new UploadStudyQualityReportCommandHandler(new StudyStageService(_db), new StudyProjectService(_db), _files, kit, Support(kit), Reports(kit))
            .Handle(new UploadStudyQualityReportCommand(taskId, new BytesUpload(name, data ?? Pdf)), default);
    }

    private async Task<StudyAttachmentContentDto> ReportFile(int user, int reportId)
    {
        var kit = Kit(user);
        return await new Application.Features.CentralStudies.QualityReports.Queries.GetFile.GetStudyQualityReportFileQueryHandler(
                new StudyProjectService(_db), _files, kit, Reports(kit))
            .Handle(new Application.Features.CentralStudies.QualityReports.Queries.GetFile.GetStudyQualityReportFileQuery(reportId), default);
    }

    private async Task<StageTaskDto> Progress(int user, int taskId, StudyTaskStatus status, decimal progress)
    {
        var kit = Kit(user);
        return await new UpdateStudyTaskProgressCommandHandler(new StudyStageService(_db), kit, Support(kit), Reports(kit))
            .Handle(new UpdateStudyTaskProgressCommand(taskId, new StudyTaskProgressDto { Status = (int)status, Progress = progress }), default);
    }

    private async Task DeleteTask(int user, int taskId)
    {
        var kit = Kit(user);
        await new DeleteStudyTaskCommandHandler(new StudyStageService(_db), kit, Support(kit)).Handle(new DeleteStudyTaskCommand(taskId), default);
    }

    private async Task DeleteStage(int user, int stageId)
    {
        var kit = Kit(user);
        await new DeleteStudyStageCommandHandler(new StudyStageService(_db), kit, Support(kit)).Handle(new DeleteStudyStageCommand(stageId), default);
    }

    private async Task<StudyProjectDto> Detail(int user, int projectId)
    {
        var kit = Kit(user);
        return await ProjectSupport(kit).DetailAsync(projectId, await kit.ViewerAsync());
    }

    private sealed class BytesUpload(string name, byte[] data) : IUploadReader
    {
        public async Task<string?> CopyFileToAsync(Stream destination, CancellationToken ct)
        {
            await destination.WriteAsync(data, ct);
            return name;
        }
    }

    private async Task<StudyProjectDto> Refer(int user, int projectId)
    {
        var kit = Kit(user);
        return await new ReferStudyProjectToQualityCommandHandler(new StudyProjectService(_db), new StudyApprovalService(_db), kit, ProjectSupport(kit))
            .Handle(new ReferStudyProjectToQualityCommand(projectId), default);
    }

    private async Task<StudyProjectDto> Approve(int user, int projectId)
    {
        var kit = Kit(user);
        return await new ApproveStudyProjectQualityCommandHandler(new StudyProjectService(_db), new UserSignatureService(_db), kit, ProjectSupport(kit),
                TestDecider.Quality(_db, kit), Reports(kit))
            .Handle(new ApproveStudyProjectQualityCommand(projectId), default);
    }

    private async Task<StudyProjectDto> BranchHeadApprove(int user, int projectId)
    {
        var kit = Kit(user);
        return await new ApproveStudyProjectQualityAsBranchHeadCommandHandler(TestDecider.Of(_db, kit), kit, ProjectSupport(kit), TestDecider.Quality(_db, kit))
            .Handle(new ApproveStudyProjectQualityAsBranchHeadCommand(projectId), default);
    }

    private async Task<StudyProjectDto> BranchHeadReturn(int user, int projectId, string reason)
    {
        var kit = Kit(user);
        return await new ReturnStudyProjectQualityAsBranchHeadCommandHandler(TestDecider.Of(_db, kit), kit, ProjectSupport(kit), TestDecider.Quality(_db, kit))
            .Handle(new ReturnStudyProjectQualityAsBranchHeadCommand(projectId, reason), default);
    }

    /// <summary>اعتماد الجودة ثم توقيع رئيس الفرع (2026-12-12)</summary>
    private async Task<StudyProjectDto> ApproveFully(int projectId)
    {
        await Approve(QualityHead, projectId);
        return await BranchHeadApprove(BranchHead, projectId);
    }

    private async Task<StudyProjectDto> Return(int user, int projectId, string reason)
    {
        var kit = Kit(user);
        return await new ReturnStudyProjectFromQualityCommandHandler(new StudyProjectService(_db), kit, ProjectSupport(kit))
            .Handle(new ReturnStudyProjectFromQualityCommand(projectId, reason), default);
    }

    private async Task<StudyProjectArchiveDto> ConfirmArchive(int user, int projectId)
    {
        var kit = Kit(user);
        var archive = new StudyArchiveSupport(new StudyDrawingService(_db), new StudyAttachmentService(_db), kit, ProjectSupport(kit), Reports(kit));
        return await new ConfirmStudyProjectArchiveCommandHandler(new StudyProjectService(_db), new StudyApprovalService(_db), kit, ProjectSupport(kit), archive)
            .Handle(new ConfirmStudyProjectArchiveCommand(projectId), default);
    }

    private async Task Close(int user, int stageId)
    {
        var kit = Kit(user);
        await new CloseStudyStageCommandHandler(new StudyStageService(_db), kit, Support(kit), Reports(kit)).Handle(new CloseStudyStageCommand(stageId), default);
    }

    private StudyProjectSupport ProjectSupport(StudyKit kit) => new(new StudyProjectService(_db), new StudyStageService(_db), kit, Reports(kit));

    private StudyQualityReportSupport Reports(StudyKit kit) => new(new StudyProjectService(_db), kit);

    private async Task<ProjectStageDto> Create(int user, int projectId, string name, int? responsible = null)
    {
        var kit = Kit(user);
        var handler = new CreateStudyStageCommandHandler(new StudyStageService(_db), kit, Support(kit));
        return await handler.Handle(new CreateStudyStageCommand(new StudyStageFormDto
        {
            ProjectId = projectId,
            Name = name,
            Weight = 20,
            ResponsibleDepartmentId = responsible
        }), default);
    }

    private async Task<ProjectStageDto> Update(int user, int stageId, StudyStageFormDto dto)
    {
        var kit = Kit(user);
        var handler = new UpdateStudyStageCommandHandler(new StudyStageService(_db), kit, Support(kit));
        return await handler.Handle(new UpdateStudyStageCommand(stageId, dto), default);
    }

    private StudyStageSupport Support(StudyKit kit) =>
        new(new StudyStageService(_db), new StudyProjectService(_db), new DepartmentService(_db), new OfficeService(_db), kit, Reports(kit));

    private static Viewer ViewerIn(int? departmentId) =>
        new(new User { RoleId = 1, BranchId = 5, DepartmentId = departmentId, FullName = "u", Email = "u@x.invalid", PasswordHash = "x" }, new HashSet<string>());

    private StudyKit Kit(int id)
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id.ToString())])) };
        var users = new UserService(_db, new HttpContextAccessor { HttpContext = context }, new NoLiveSessions());
        return new StudyKit(users, new UserPermissionService(_db), new StudyActivityLogService(_db), new StudyApprovalService(_db),
            new NotificationService(_db, new SilentPusher()), new StudyRequestService(_db), new StudyAssignmentService(_db),
            new StudyResponseService(_db), new StudyStartOrderService(_db), new StudyDiwanTransactionService(_db),
            new StudyProjectService(_db), null!, _mapper);
    }

    private void AddProject(int id, int studyBranchId, int manager)
    {
        _db.StudyRequests.Add(new StudyRequest
        {
            Id = id,
            BranchId = 5,
            StudyBranchId = studyBranchId,
            CreatedByUserId = manager,
            RequestNumber = $"R{id}",
            RequestDate = DateTime.Today,
            Status = StudyDocumentStatus.Approved,
            CreatedAt = DateTime.Now
        });
        _db.StudyProjects.Add(new StudyProject
        {
            Id = id,
            RequestId = id,
            BranchId = 5,
            ManagerUserId = manager,
            CreatedByUserId = manager,
            Code = $"P{id}",
            Name = $"مشروع {id}",
            PlannedStartDate = DateTime.Today,
            PlannedEndDate = DateTime.Today.AddMonths(3),
            Status = StudyProjectStatus.Running,
            QualityPhase = StudyQualityPhase.Execution,
            CreatedAt = DateTime.Now
        });
    }

    private void AddUser(int id, int? departmentId, string name, IEnumerable<string> permissions, string? role = null)
    {
        _db.Roles.Add(new Role { Id = id, Name = role ?? $"Role-{id}" });
        _db.Users.Add(new User
        {
            Id = id,
            RoleId = id,
            BranchId = departmentId == null ? null : 5,
            DepartmentId = departmentId,
            FullName = name,
            Email = $"user{id}@test.invalid",
            PasswordHash = "test",
            IsActive = true
        });
        foreach (var permission in permissions)
            _db.RolePermissions.Add(new RolePermission { RoleId = id, PermissionId = _db.Permissions.Local.Single(p => p.Name == permission).Id });
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private sealed class NoLiveSessions : ILiveSessions
    {
        public void CloseUser(int userId) { }
        public void CloseToken(string tokenHash) { }
    }

    private sealed class SilentPusher : INotificationPusher
    {
        public Task PushAsync(IReadOnlyCollection<Notification> notifications) => Task.CompletedTask;
    }
}
