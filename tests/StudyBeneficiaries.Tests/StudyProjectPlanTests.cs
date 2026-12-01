using System.Security.Claims;
using Application.Common;
using Application.DTOs.Request;
using Application.DTOs.Response;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.Stages;
using Application.Features.CentralStudies.Stages.Commands.Create;
using Application.Features.CentralStudies.Stages.Commands.Delete;
using Application.Features.CentralStudies.Stages.Commands.Update;
using Application.Helper.Profiles;
using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Domain.Entities.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// خطة المشروع بلا أنواع مراحل (قرار المستخدم 2026-12-01): مشروع الفرع الجغرافي يديره التنسيق والارتباط وحده،
/// ومشروع المركزية لا يديره التنسيق؛ مراحل المستندات لا تُعدَّل ولا تدخل في نسبة الإنجاز.
/// </summary>
public sealed class StudyProjectPlanTests : IDisposable
{
    private const int CoordinationHead = 21;
    private const int ProjectManagement = 22;
    private const int Admin = 25;
    private const int Coordination = 18;
    private const int Management = 30;
    private const int Architecture = 31;
    private const int CentralProject = 1;
    private const int RegionalProject = 2;
    private const int DocumentStage = 100;

    private static readonly string[] StagePermissions =
        ["CreateStudyStage", "EditStudyStage", "DeleteStudyStage", "CloseStudyStage", "ViewStudyProjects"];

    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<CentralStudiesProfile>(), NullLoggerFactory.Instance).CreateMapper();

    public StudyProjectPlanTests()
    {
        _db.Branches.Add(new Branch { Id = 5, Name = "الدراسات" });
        _db.Departments.AddRange(
            new Department { Id = Coordination, BranchId = 5, Name = "التنسيق والارتباط" },
            new Department { Id = Management, BranchId = 5, Name = "إدارة المشاريع" },
            new Department { Id = Architecture, BranchId = 5, Name = "المعماري" });
        var names = StagePermissions.Prepend("SignStudyAsCoordination").ToArray();
        for (var i = 0; i < names.Length; i++) _db.Permissions.Add(new Permission { Id = i + 1, Name = names[i] });
        AddUser(CoordinationHead, Coordination, "رئيس التنسيق", names);
        AddUser(ProjectManagement, Management, "مدير التخطيط", StagePermissions);
        AddUser(Admin, null, "المدير", [], "SuperAdmin");

        _db.StudyBranches.AddRange(
            new StudyBranch { Id = 1, BranchId = 5, Code = 0, Name = "المركزية", Track = StudyTrack.Full, IsActive = true },
            new StudyBranch { Id = 2, BranchId = 5, Code = 3, Name = "الوسطى", Track = StudyTrack.Coordination, IsActive = true });
        AddProject(CentralProject, studyBranchId: 1, manager: ProjectManagement);
        AddProject(RegionalProject, studyBranchId: 2, manager: CoordinationHead);
        _db.ProjectStages.Add(new ProjectStage
        {
            Id = DocumentStage, ProjectId = CentralProject, Name = StudyRules.Name(StudyLinkedDocument.Request),
            LinkedDocument = StudyLinkedDocument.Request, SortOrder = 1, Status = StudyStageStatus.Closed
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
        Assert.Equal(0, StudyRules.ProjectProgress(documents));
        Assert.False(StudyRules.ReadyForCompletion(documents.Select(s => (s.LinkedDocument, s.Status)).ToList()));

        var work = new ProjectStage { Status = StudyStageStatus.Closed, Weight = 40 };
        var open = new ProjectStage { Status = StudyStageStatus.NotStarted, Weight = 60 };
        Assert.Equal(40, StudyRules.ProjectProgress([.. documents, work, open]));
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
            Status = (int)StudyProjectStatus.Running, BranchId = 5, Track = (int)StudyTrack.Coordination,
            Stages = [new ProjectStageDto { Status = (int)StudyStageStatus.NotStarted, ResponsibleDepartmentId = Management }]
        };
        StudyProjectSupport.ApplyFlags(dto, viewer, managesPlan: false);
        Assert.False(dto.CanAddStage || dto.CanEditStages || dto.CanDeleteStages || dto.CanCloseStages || dto.Stages[0].CanAddTask);

        StudyProjectSupport.ApplyFlags(dto, viewer, managesPlan: true);
        Assert.True(dto.CanAddStage && dto.CanEditStages && dto.CanDeleteStages && dto.CanCloseStages && dto.Stages[0].CanAddTask);
    }

    private async Task<ProjectStageDto> Create(int user, int projectId, string name, int? responsible = null)
    {
        var kit = Kit(user);
        var handler = new CreateStudyStageCommandHandler(new StudyStageService(_db), kit, Support(kit));
        return await handler.Handle(new CreateStudyStageCommand(new StudyStageFormDto
        {
            ProjectId = projectId, Name = name, Weight = 20, ResponsibleDepartmentId = responsible
        }), default);
    }

    private async Task<ProjectStageDto> Update(int user, int stageId, StudyStageFormDto dto)
    {
        var kit = Kit(user);
        var handler = new UpdateStudyStageCommandHandler(new StudyStageService(_db), kit, Support(kit));
        return await handler.Handle(new UpdateStudyStageCommand(stageId, dto), default);
    }

    private StudyStageSupport Support(StudyKit kit) =>
        new(new StudyStageService(_db), new StudyProjectService(_db), new DepartmentService(_db), new OfficeService(_db), kit);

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
            Id = id, BranchId = 5, StudyBranchId = studyBranchId, CreatedByUserId = manager, RequestNumber = $"R{id}",
            RequestDate = DateTime.Today, Status = StudyDocumentStatus.Approved, CreatedAt = DateTime.Now
        });
        _db.StudyProjects.Add(new StudyProject
        {
            Id = id, RequestId = id, BranchId = 5, ManagerUserId = manager, CreatedByUserId = manager, Code = $"P{id}",
            Name = $"مشروع {id}", PlannedStartDate = DateTime.Today, PlannedEndDate = DateTime.Today.AddMonths(3),
            Status = StudyProjectStatus.Running, CreatedAt = DateTime.Now
        });
    }

    private void AddUser(int id, int? departmentId, string name, IEnumerable<string> permissions, string? role = null)
    {
        _db.Roles.Add(new Role { Id = id, Name = role ?? $"Role-{id}" });
        _db.Users.Add(new User
        {
            Id = id, RoleId = id, BranchId = departmentId == null ? null : 5, DepartmentId = departmentId, FullName = name,
            Email = $"user{id}@test.invalid", PasswordHash = "test", IsActive = true
        });
        foreach (var permission in permissions)
            _db.RolePermissions.Add(new RolePermission { RoleId = id, PermissionId = _db.Permissions.Local.Single(p => p.Name == permission).Id });
    }

    public void Dispose() => _db.Dispose();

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
