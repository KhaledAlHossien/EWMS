using System.Security.Claims;
using System.Text;
using Application.Common;
using Application.DTOs.Response;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.Projects.Commands.RequestCompletion;
using Application.Features.CentralStudies.Schedules;
using Application.Features.CentralStudies.Schedules.Commands.Submit;
using Application.Features.CentralStudies.Schedules.Commands.Upload;
using Application.Features.CentralStudies.Schedules.Queries.GetTimeline;
using Application.Helper.Profiles;
using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Domain.Entities.CentralStudiesBranch;
using Infrastructure.Files;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// خطوة مخطط التنفيذ الزمني الإلزامية بعد اعتماد ضبط الجودة (قرار المستخدم 2026-12-03): التخطيط وإدارة المشاريع يرفع PDF وXML
/// من MS Project ثم يؤكد، وبعدها فقط يُطلب الإنجاز. الملفات في مجلد مؤقت حقيقي (FileStore)، ويُقرأ XML كما سيُعرض.
/// </summary>
public sealed class StudyScheduleStepTests : IDisposable
{
    private const int ProjectManager = 22;
    private const int Planner = 27;
    private const int Architect = 28;
    private const int Management = 30;
    private const int Architecture = 31;
    private const int Project = 1;

    private static readonly string[] ManagerPermissions =
        ["ViewStudyProjects", "EditStudyProject", "CreateStudyStage", "EditStudyStage", "DeleteStudyStage", "CloseStudyStage", "CreateStudyTask"];

    private readonly string _root = Path.Combine(Path.GetTempPath(), "ewms-schedule-tests", Guid.NewGuid().ToString("N"));
    private readonly FileStore _files;
    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<CentralStudiesProfile>(), NullLoggerFactory.Instance).CreateMapper();

    public StudyScheduleStepTests()
    {
        _files = new FileStore(new FileStorageSettings(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["FileStorage:Root"] = _root }).Build()));

        _db.Branches.Add(new Branch { Id = 5, Name = "الدراسات" });
        _db.Departments.AddRange(
            new Department { Id = Management, BranchId = 5, Name = "إدارة المشاريع" },
            new Department { Id = Architecture, BranchId = 5, Name = "المعماري" });
        var names = ManagerPermissions.Append(StudyPermissions.UploadSchedule).ToArray();
        for (var i = 0; i < names.Length; i++) _db.Permissions.Add(new Permission { Id = i + 1, Name = names[i] });
        AddUser(ProjectManager, Management, "مدير المشروع", ManagerPermissions);
        AddUser(Planner, Management, "التخطيط", ["ViewStudyProjects", StudyPermissions.UploadSchedule]);
        AddUser(Architect, Architecture, "مهندس معماري", ["ViewStudyProjects"]);

        _db.StudyBranches.Add(new StudyBranch { Id = 1, BranchId = 5, Code = 0, Name = "المركزية", Track = StudyTrack.Full, IsActive = true });
        _db.StudyRequests.Add(new StudyRequest
        {
            Id = Project, BranchId = 5, StudyBranchId = 1, CreatedByUserId = ProjectManager, RequestNumber = "R1",
            RequestDate = DateTime.Today, Status = StudyDocumentStatus.Approved, CreatedAt = DateTime.Now
        });
        _db.StudyProjects.Add(new StudyProject
        {
            Id = Project, RequestId = Project, BranchId = 5, ManagerUserId = ProjectManager, CreatedByUserId = ProjectManager, Code = "P1",
            Name = "تأهيل مدرسة", PlannedStartDate = DateTime.Today, PlannedEndDate = DateTime.Today.AddMonths(3),
            Status = StudyProjectStatus.Running, QualityPhase = StudyQualityPhase.Execution, CreatedAt = DateTime.Now
        });
        // مرحلة عمل مغلقة: المشروع جاهز للإنجاز من جهة المراحل
        _db.ProjectStages.Add(new ProjectStage
        {
            Id = 10, ProjectId = Project, Name = "المخططات", SortOrder = 1, Weight = 100, Status = StudyStageStatus.Closed,
            ResponsibleDepartmentId = Management
        });
        _db.SaveChanges();
    }

    [Fact]
    public async Task The_schedule_is_uploaded_and_confirmed_after_quality_before_completion()
    {
        // قبل اعتماد الجودة: لا رفع
        await Assert.ThrowsAsync<InvalidOperationException>(() => Upload(Planner, StudyScheduleFileKind.Pdf, "plan.pdf", Pdf));
        SetPhase(StudyQualityPhase.QualityApproved);

        // لمن يملك الصلاحية وحده (مدير المشروع يطلب الإنجاز ولا يرفع)
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Upload(ProjectManager, StudyScheduleFileKind.Pdf, "plan.pdf", Pdf));
        // الإنجاز قبل المخطط مرفوض، والتأكيد بلا ملف PDF مرفوض
        await Assert.ThrowsAsync<InvalidOperationException>(() => RequestCompletion(ProjectManager));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(Planner));

        // النوع من المحتوى: ليس PDF، وXML ليس مخططاً من P6 ولا من MS Project
        await Assert.ThrowsAsync<InvalidOperationException>(() => Upload(Planner, StudyScheduleFileKind.Pdf, "plan.pdf", Encoding.UTF8.GetBytes("ليس PDF")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Upload(Planner, StudyScheduleFileKind.Xml, "plan.xml", Encoding.UTF8.GetBytes("<Project><Tasks/></Project>")));
        Assert.Empty(_db.StudyScheduleFiles);

        var afterPdf = await Upload(Planner, StudyScheduleFileKind.Pdf, "المخطط.pdf", Pdf);
        Assert.Single(afterPdf.ScheduleFiles);
        Assert.True(afterPdf.CanUploadSchedule);
        Assert.True(afterPdf.CanSubmitSchedule);   // الـ PDF يكفي، وXML اختياري
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Timeline(ProjectManager));   // لا عرض تفاعلي بلا XML

        var afterXml = await Upload(Planner, StudyScheduleFileKind.Xml, "المخطط.xml", Encoding.UTF8.GetBytes(PrimaveraSample.Xml));
        Assert.Equal([(int)StudyScheduleFileKind.Pdf, (int)StudyScheduleFileKind.Xml], afterXml.ScheduleFiles.Select(f => f.Kind));
        Assert.True(afterXml.CanSubmitSchedule);
        Assert.All(_db.StudyScheduleFiles, f => Assert.True(File.Exists(Path.Combine(_root, f.StorageKey))));
        Assert.All(_db.StudyScheduleFiles, f => Assert.StartsWith($"studies/projects/{Project}/", f.StorageKey));

        // من لا يرى المشروع كاملاً لا يرى المخطط
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Timeline(Architect));
        var timeline = await Timeline(ProjectManager);
        Assert.Equal("Primavera P6", timeline.Format);
        Assert.Equal(PrimaveraSample.TaskCount, timeline.TaskCount);

        var submitted = await Submit(Planner);
        Assert.Equal((int)StudyQualityPhase.ScheduleUploaded, submitted.QualityPhase);
        Assert.Equal("التخطيط", submitted.ScheduleSubmittedByName);
        Assert.False(submitted.CanSubmitSchedule);
        Assert.True(_db.Notifications.Any(n => n.UserId == ProjectManager));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(Planner));   // مرة واحدة

        // يُستبدل الملف قبل طلب الإنجاز: سطر واحد لكل نوع
        var oldKey = _db.StudyScheduleFiles.Single(f => f.Kind == StudyScheduleFileKind.Pdf).StorageKey;
        await Upload(Planner, StudyScheduleFileKind.Pdf, "المخطط-2.pdf", Pdf);
        var pdf = _db.StudyScheduleFiles.Single(f => f.Kind == StudyScheduleFileKind.Pdf);
        Assert.Equal("المخطط-2.pdf", pdf.FileName);
        Assert.NotEqual(oldKey, pdf.StorageKey);

        var completion = await RequestCompletion(ProjectManager);
        Assert.NotEmpty(completion.Approvals);
        Assert.False(completion.CanUploadSchedule);
        // أثناء توقيع الإنجاز لا يُستبدل المخطط
        await Assert.ThrowsAsync<InvalidOperationException>(() => Upload(Planner, StudyScheduleFileKind.Xml, "x.xml", Encoding.UTF8.GetBytes(MsProjectSample.Xml)));
    }

    [Fact]
    public async Task A_pdf_alone_completes_the_step()
    {
        SetPhase(StudyQualityPhase.QualityApproved);
        await Upload(Planner, StudyScheduleFileKind.Pdf, "المخطط.pdf", Pdf);

        var submitted = await Submit(Planner);
        Assert.Equal((int)StudyQualityPhase.ScheduleUploaded, submitted.QualityPhase);
        Assert.Single(submitted.ScheduleFiles);
        // ويُضاف XML بعد التأكيد للعرض التفاعلي ما لم يُطلب الإنجاز
        var withXml = await Upload(Planner, StudyScheduleFileKind.Xml, "المخطط.xml", Encoding.UTF8.GetBytes(MsProjectSample.Xml));
        Assert.Equal(2, withXml.ScheduleFiles.Count);
        Assert.Equal("MS Project", (await Timeline(ProjectManager)).Format);

        var completion = await RequestCompletion(ProjectManager);
        Assert.NotEmpty(completion.Approvals);
    }

    [Fact]
    public void Who_sees_and_who_uploads_the_schedule()
    {
        var planner = ViewerWith(Management, "ViewStudyProjects", StudyPermissions.UploadSchedule);
        var architect = ViewerWith(Architecture, "ViewStudyProjects");
        Assert.True(StudyScheduleRules.CanView(planner, 5, viewsFullProject: false));
        Assert.False(StudyScheduleRules.CanView(architect, 5, viewsFullProject: false));
        Assert.True(StudyScheduleRules.CanView(architect, 5, viewsFullProject: true));
        Assert.False(StudyScheduleRules.CanView(planner, 6, viewsFullProject: true));   // فرع آخر

        Assert.False(StudyScheduleRules.CanUpload(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityControl, false));
        Assert.True(StudyScheduleRules.CanUpload(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, false));
        Assert.True(StudyScheduleRules.CanUpload(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, false));
        Assert.False(StudyScheduleRules.CanUpload(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, true));
        Assert.False(StudyScheduleRules.CanUpload(architect, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, false));

        Assert.True(StudyScheduleRules.CanSubmit(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, hasPdf: true));
        Assert.False(StudyScheduleRules.CanSubmit(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, hasPdf: false));
        Assert.False(StudyScheduleRules.CanSubmit(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, hasPdf: true));

        Assert.True(StudyScheduleRules.IsCompletionPending([StudyDecision.Approved, StudyDecision.Pending]));
        Assert.False(StudyScheduleRules.IsCompletionPending([StudyDecision.Rejected, StudyDecision.Pending]));
        Assert.False(StudyScheduleRules.IsCompletionPending([]));
    }

    /// <summary>أصغر PDF يقبله فحص المحتوى (التوقيع %PDF-)</summary>
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF\n");

    private void SetPhase(StudyQualityPhase phase)
    {
        _db.StudyProjects.Single(p => p.Id == Project).QualityPhase = phase;
        _db.SaveChanges();
    }

    private async Task<StudyProjectDto> Upload(int user, StudyScheduleFileKind kind, string name, byte[] data)
    {
        var kit = Kit(user);
        return await new UploadStudyScheduleFileCommandHandler(new StudyProjectService(_db), _files, kit, ProjectSupport(kit), Schedule(kit))
            .Handle(new UploadStudyScheduleFileCommand(Project, (int)kind, new BytesUpload(name, data)), default);
    }

    private async Task<StudyProjectDto> Submit(int user)
    {
        var kit = Kit(user);
        return await new SubmitStudyScheduleCommandHandler(new StudyProjectService(_db), kit, ProjectSupport(kit))
            .Handle(new SubmitStudyScheduleCommand(Project), default);
    }

    private async Task<StudyScheduleTimelineDto> Timeline(int user)
    {
        var kit = Kit(user);
        return await new GetStudyScheduleTimelineQueryHandler(new StudyProjectService(_db), _files, kit, Schedule(kit))
            .Handle(new GetStudyScheduleTimelineQuery(Project), default);
    }

    private async Task<StudyProjectDto> RequestCompletion(int user)
    {
        var kit = Kit(user);
        return await new RequestStudyProjectCompletionCommandHandler(new StudyProjectService(_db), new StudyApprovalService(_db), kit, ProjectSupport(kit))
            .Handle(new RequestStudyProjectCompletionCommand(Project), default);
    }

    private StudyProjectSupport ProjectSupport(StudyKit kit) => new(new StudyProjectService(_db), new StudyStageService(_db), kit);

    private StudyScheduleSupport Schedule(StudyKit kit) => new(new StudyApprovalService(_db), kit, ProjectSupport(kit));

    private static Viewer ViewerWith(int departmentId, params string[] permissions) =>
        new(new User { RoleId = 1, BranchId = 5, DepartmentId = departmentId, FullName = "u", Email = "u@x.invalid", PasswordHash = "x" },
            permissions.ToHashSet());

    private StudyKit Kit(int id)
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id.ToString())])) };
        var users = new UserService(_db, new HttpContextAccessor { HttpContext = context }, new NoLiveSessions());
        return new StudyKit(users, new UserPermissionService(_db), new StudyActivityLogService(_db), new StudyApprovalService(_db),
            new NotificationService(_db, new SilentPusher()), new StudyRequestService(_db), new StudyAssignmentService(_db),
            new StudyResponseService(_db), new StudyStartOrderService(_db), new StudyDiwanTransactionService(_db),
            new StudyProjectService(_db), null!, _mapper);
    }

    private void AddUser(int id, int departmentId, string name, IEnumerable<string> permissions)
    {
        _db.Roles.Add(new Role { Id = id, Name = $"Role-{id}" });
        _db.Users.Add(new User
        {
            Id = id, RoleId = id, BranchId = 5, DepartmentId = departmentId, FullName = name,
            Email = $"user{id}@test.invalid", PasswordHash = "test", IsActive = true
        });
        foreach (var permission in permissions)
            _db.RolePermissions.Add(new RolePermission { RoleId = id, PermissionId = _db.Permissions.Local.Single(p => p.Name == permission).Id });
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private sealed class BytesUpload(string name, byte[] data) : IUploadReader
    {
        public async Task<string?> CopyFileToAsync(Stream destination, CancellationToken ct)
        {
            await destination.WriteAsync(data, ct);
            return name;
        }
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
