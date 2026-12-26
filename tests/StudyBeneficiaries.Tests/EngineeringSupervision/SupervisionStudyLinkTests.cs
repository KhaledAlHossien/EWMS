using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.Branches.Commands.Delete;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Lookups;
using Application.Features.CentralStudies.Lookups.Catalogs.Commands.Delete;
using Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Delete;
using Application.Features.CentralStudies.Projects.Commands.ConfirmHandover;
using Application.Features.CentralStudies.Projects.Commands.Reopen;
using Application.Features.DeviceInventory.Sites.Commands.Delete;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Projects.Queries.GetById;
using Application.Features.EngineeringSupervision.Studies.Queries.GetDrawingFile;
using Application.Features.EngineeringSupervision.Studies.Queries.GetPackage;
using Application.Features.EngineeringSupervision.Studies.Queries.GetQualityReportFile;
using Application.Features.EngineeringSupervision.Studies.Queries.GetReady;
using Application.Features.EngineeringSupervision.Studies.Queries.GetScheduleFile;
using Application.Features.EngineeringSupervision.Studies.Queries.GetTimeline;
using Application.Features.Users.Commands.Delete;
using Application.Interfaces.MapLayers;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.DeviceInventory;
using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using Xunit;
using Department = Domain.Entities.Organization.Department;
using SystemBranch = Domain.Entities.Organization.Branch;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>الوصل بالدراسات: «جاهز للتنفيذ» وإشعاراته، ملف الدراسة للقراءة، حراسة الحذف، والخريطة</summary>
public sealed class SupervisionStudyLinkTests : IDisposable
{
    private const int Admin = 99, Diwan = 98;

    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private async Task<List<string>> Ready(SupervisionReadyStudyFilterDto? filter = null) =>
        (await _w.As(Head, new GetSupervisionReadyStudiesQuery(filter ?? new()))).Items.Select(s => s.Code).ToList();

    private Task<int> CatchUp(DateTime now) => _w.Background((SupervisionStudyNotices notices) => notices.CatchUpAsync(now));

    [Fact]
    public async Task Delivered_studies_wait_until_a_project_is_opened()
    {
        _w.AddStudy(101, "0-26-2/R", "مشفى", StudyProjectStatus.Completed, DateTime.Now.AddDays(-3));
        _w.AddStudy(102, "0-26-3/R", "جارية", StudyProjectStatus.Running);
        Assert.Equal(["0-26-1/R", "0-26-2/R"], await Ready());
        Assert.Equal(["0-26-2/R"], await Ready(new() { Search = "مشفى" }));
        Assert.Empty(await Ready(new() { GovernorateCode = "SY09" }));

        var study = (await _w.As(Head, new GetSupervisionReadyStudiesQuery(new()))).Items.First();
        Assert.Equal(("المركزية", "وزارة التربية", "مديرية التربية", "مدرسة الميدان", "مهندس الدراسات"),
            (study.StudyBranchName, study.OwnerName, study.SubOwnerName, study.SiteName, study.CoordinatorName));
        Assert.NotNull(study.DeliveredAt);

        await _w.Open(StudyForm());
        Assert.Equal(["0-26-2/R"], await Ready());
    }

    [Fact]
    public async Task Confirming_the_handover_tells_who_opens_supervision_projects()
    {
        _w.AddUser(Diwan, StudiesBranch, "الديوان", "ViewStudyProjects", StudyPermissions.ConfirmHandover);
        _w.AddStudy(101, "0-26-2/R", "مشفى", StudyProjectStatus.Running);
        await _w.As(Diwan, new ConfirmStudyProjectHandoverCommand(101));

        foreach (var holder in new[] { Head, Stranger, Organization })
        {
            var note = Assert.Single(_w.NotesOf(holder));
            Assert.Equal((NotificationType.SupervisionStudyReady, SupervisionKit.ReadyNotice, (int?)101), (note.Type, note.RelatedEntityType, note.RelatedEntityId));
            Assert.Contains("0-26-2/R — مشفى", note.Message);
        }
        Assert.Empty(_w.NotesOf(Follower));   // يعرض ولا يفتح
        Assert.Contains("0-26-2/R", await Ready());
    }

    [Fact]
    public async Task A_reopened_study_tells_the_follower_and_leaves_the_ready_list()
    {
        _w.AddUser(Diwan, StudiesBranch, "يعيد الفتح", "ViewStudyProjects", StudyPermissions.ReopenProject);
        _w.AddStudy(101, "0-26-2/R", "مشفى", StudyProjectStatus.Completed, DateTime.Now.AddDays(-3));
        var project = await _w.Open(StudyForm());
        _w.Change(db => db.Notifications.RemoveRange(db.Notifications));
        var reopen = new StudyProjectReopenDto { Reason = "تعديل المخططات", PlannedEndDate = DateTime.Today.AddDays(30) };

        await _w.As(Diwan, new ReopenStudyProjectCommand(Study, reopen));
        var note = Assert.Single(_w.NotesOf(Follower));
        Assert.Equal((NotificationType.SupervisionStudyReady, SupervisionKit.ProjectNotice, (int?)project.Id), (note.Type, note.RelatedEntityType, note.RelatedEntityId));
        Assert.Contains("V2: تعديل المخططات", note.Message);
        var seen = await _w.As(Head, new GetSupervisionProjectByIdQuery(project.Id));
        Assert.Equal((1, 2, true), (seen.StudyVersion, seen.StudyCurrentVersion, seen.HasNewerStudyVersion));

        // بلا مشروع إشراف: تخرج من القائمة حتى يكتمل إصدارها، ولا متابع يُشعَر
        await _w.As(Diwan, new ReopenStudyProjectCommand(101, reopen));
        Assert.Single(_w.NotesOf(Follower));
        Assert.Empty(await Ready());

        // اكتمل الإصدار الثاني لكل منهما
        foreach (var id in new[] { Study, 101 })
        {
            _w.Change(db =>
            {
                var study = db.StudyProjects.Single(p => p.Id == id);
                study.Status = StudyProjectStatus.Completed;
                db.StudyProjectRevisions.Single(r => r.ProjectId == id).CompletedAt = DateTime.Now;
            });
            var delivered = _w.Read(db => db.StudyProjects.Single(p => p.Id == id));
            await _w.Background(async (SupervisionStudyNotices notices) => { await notices.DeliveredAsync(delivered); return 0; });
        }
        Assert.Contains("اكتمل الإصدار V2", _w.NotesOf(Follower).Last().Message);
        Assert.Contains("(V2)", Assert.Single(_w.NotesOf(Head)).Message);
        Assert.Equal(["0-26-2/R"], await Ready());
    }

    [Fact]
    public async Task Whoever_gets_the_permission_later_is_told_once()
    {
        _w.AddStudy(101, "0-26-2/R", "قديمة", StudyProjectStatus.Completed, DateTime.Now.AddDays(-31));
        _w.AddStudy(102, "0-26-3/R", "الآن", StudyProjectStatus.Completed, DateTime.Now.AddMinutes(-1));
        Assert.Equal(3, await CatchUp(DateTime.Now));   // الدراسة الأولى لأصحاب الصلاحية الثلاثة
        Assert.Equal(0, await CatchUp(DateTime.Now));
        _w.AddUser(20, Branch, "جديد", SupervisionPermissions.CreateProject);
        Assert.Equal(1, await CatchUp(DateTime.Now));
        Assert.Contains("0-26-1/R", Assert.Single(_w.NotesOf(20)).Message);

        await _w.Open(StudyForm());
        _w.AddUser(21, Branch, "بعد الفتح", SupervisionPermissions.CreateProject);
        Assert.Equal(0, await CatchUp(DateTime.Now));
    }

    [Fact]
    public async Task The_study_file_is_read_through_the_supervision_project_only()
    {
        SeedStudyFiles();
        var project = await _w.Open(StudyForm());
        var package = await _w.As(Follower, new GetSupervisionStudyPackageQuery(project.Id));
        Assert.Equal(("0-26-1/R", 1, 1, "مهندس الدراسات", "مهندس الدراسات"), (package.Code, package.Version, package.OpenedVersion, package.DeliveredByName, package.CoordinatorName));
        Assert.NotNull(package.DeliveredAt);
        Assert.Equal(["مخطط.pdf"], Assert.Single(package.Drawings).Files.Select(f => f.FileName));   // المرفوض لا يظهر
        Assert.Equal((2, true, "تقرير.pdf"), (package.ScheduleFiles.Count, package.HasTimeline, package.QualityReport?.FileName));

        // يُنزَّل ما في القائمة وحده
        Assert.Equal("مخطط.pdf", (await _w.As(Follower, new GetSupervisionStudyDrawingFileQuery(project.Id, 201))).FileName);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.As(Follower, new GetSupervisionStudyDrawingFileQuery(project.Id, 202)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.As(Follower, new GetSupervisionStudyDrawingFileQuery(project.Id, 203)));
        Assert.Equal("الجدول.pdf", (await _w.As(Follower, new GetSupervisionStudyScheduleFileQuery(project.Id, 1))).FileName);
        Assert.Equal("تقرير.pdf", (await _w.As(Follower, new GetSupervisionStudyQualityReportFileQuery(project.Id))).FileName);
        Assert.NotEmpty((await _w.As(Follower, new GetSupervisionStudyTimelineQuery(project.Id))).Tasks);

        // الحدّ مشروع الإشراف نفسه، ومشروع بلا دراسة لا ملف له
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionStudyPackageQuery(project.Id)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionStudyDrawingFileQuery(project.Id, 201)));
        var existing = await _w.Open();
        Assert.Contains("بلا دراسة", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new GetSupervisionStudyPackageQuery(existing.Id)))).Message);
    }

    [Fact]
    public async Task What_supervision_uses_is_not_deleted()
    {
        _w.Change(db =>
        {
            db.Roles.Add(new Role { Id = Admin, Name = "SuperAdmin" });
            db.Users.Add(new User { Id = Admin, RoleId = Admin, FullName = "المدير", Email = "admin@test.invalid", PasswordHash = "x", IsActive = true });
            db.Sites.Add(new Site { Id = 2, Name = "موقع الإشراف", GovernorateCode = "SY01", Latitude = 33.5, Longitude = 36.31 });
            db.StudyBeneficiaries.Add(new StudyBeneficiary { Id = 2, Name = "محافظة دمشق", IsActive = true });
            db.StudySubBeneficiaries.Add(new StudySubBeneficiary { Id = 2, MainBeneficiaryId = 2, Name = "الخدمات", IsActive = true });
            db.Branches.Add(new SystemBranch { Id = 50, Name = "إشراف بلا موظفين" });
            db.SupervisionExecutingBranches.Add(new() { Id = 50, BranchId = 50, Name = "تنفيذ" });
        });
        var form = ProjectForm();
        (form.SiteId, form.OwnerBeneficiaryId, form.SubBeneficiaryId) = (2, 2, 2);
        await _w.Open(form);

        async Task<string> Refused<T>(MediatR.IRequest<T> request) => (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Admin, request))).Message;
        Assert.Contains("الإشراف الهندسي", await Refused(new DeleteUserCommand(Follower)));
        Assert.Contains("الإشراف الهندسي", await Refused(new DeleteUserCommand(Head)));
        Assert.Contains("إشراف هندسي", await Refused(new DeleteSiteCommand(2)));
        Assert.Contains("الإشراف الهندسي", await Refused(new DeleteBranchCommand(50)));
        Assert.Contains("مشاريع إشراف", await Refused(new DeleteStudyLookupCommand(StudyLookupKind.Beneficiary, 2)));
        Assert.Contains("مشاريع إشراف", await Refused(new DeleteStudySubBeneficiaryCommand(2)));
    }

    [Fact]
    public async Task Supervision_projects_appear_on_the_branch_map()
    {
        await _w.Open(StudyForm());
        await _w.Open();
        var noSite = ProjectForm("E-2");
        noSite.SiteId = null;
        await _w.Open(noSite);
        var cancelled = await _w.Open(ProjectForm("E-3"));
        _w.Change(db => db.SupervisionProjects.Single(p => p.Id == cancelled.Id).Status = SupervisionProjectStatus.Cancelled);

        Task<int> Count(Dictionary<string, List<string>> filter, int branch = Branch) => _w.Background(async (IEnumerable<IMapLayerProvider> providers) =>
            (await providers.Single(p => p.Key == "supervision").GetSitesAsync(branch, filter)).Sum(s => s.Count));
        Assert.Equal(2, await Count([]));
        Assert.Equal(1, await Count(new() { ["status"] = ["4"] }));
        Assert.Equal(1, await Count(new() { ["workType"] = [((int)StudyWorkType.Construction).ToString()] }));
        Assert.Equal(2, await Count(new() { ["executingBranch"] = [Executing.ToString()] }));
        Assert.Equal(0, await Count([], OtherBranch));
        Assert.Equal([Branch], await _w.Background((IEnumerable<IMapLayerProvider> providers) => providers.Single(p => p.Key == "supervision").BranchesWithDataAsync()));
    }

    /// <summary>مخطط معتمد بملفه، وآخر مرفوض، وكتاب للمشروع، وملفا الجدول الزمني، وتقرير ضبط الجودة</summary>
    private void SeedStudyFiles()
    {
        string Store(int n, byte[] data)
        {
            var key = $"studies/projects/{Study}/{n:D32}";
            var path = _w.PathOf(key);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, data);
            return key;
        }

        _w.Change(db =>
        {
            var referred = DateTime.Now.AddDays(-20);
            db.StudyProjects.Single(p => p.Id == Study).QualityReferredAt = referred;
            db.Departments.Add(new Department { Id = 1, BranchId = StudiesBranch, Name = "الإنشائي" });
            db.StudyAttachmentTypes.Add(new StudyAttachmentType { Id = 1, Name = "مخطط", IsActive = true });
            StructuralDrawing Drawing(int id, DrawingStatus status) => new()
            {
                Id = id, ProjectId = Study, DepartmentId = 1, PreparedByUserId = StudyEngineer, Name = $"مخطط {id}", DrawingNumber = $"S-{id}",
                DrawingDate = DateTime.Today, Status = status, CreatedAt = DateTime.Now
            };
            db.ProjectDrawings.AddRange(Drawing(50, DrawingStatus.Approved), Drawing(51, DrawingStatus.Rejected));
            StudyAttachment Attached(int id, string name, int? drawing, int? project = null) => new()
            {
                Id = id, DrawingId = drawing, ProjectId = project, AttachmentTypeId = 1, FileName = name, ContentType = "application/pdf",
                Size = Pdf.Length, StorageKey = Store(id, Pdf), UploadedByUserId = StudyEngineer, UploadedAt = DateTime.Now
            };
            db.StudyAttachments.AddRange(Attached(201, "مخطط.pdf", 50), Attached(202, "مرفوض.pdf", 51), Attached(203, "مراسلات.pdf", null, Study));
            StudyScheduleFile Schedule(StudyScheduleFileKind kind, string name, byte[] data) => new()
            {
                ProjectId = Study, Kind = kind, FileName = name, ContentType = "application/octet-stream", Size = data.Length,
                StorageKey = Store(300 + (int)kind, data), UploadedByUserId = StudyEngineer, UploadedAt = DateTime.Now
            };
            db.StudyScheduleFiles.AddRange(Schedule(StudyScheduleFileKind.Pdf, "الجدول.pdf", Pdf),
                Schedule(StudyScheduleFileKind.Xml, "الجدول.xml", System.Text.Encoding.UTF8.GetBytes(MsProjectSample.Xml)));
            db.StudyQualityReports.Add(new StudyQualityReport
            {
                ProjectId = Study, ReferredAt = referred, FileName = "تقرير.pdf", ContentType = "application/pdf", Size = Pdf.Length,
                StorageKey = Store(400, Pdf), UploadedByUserId = StudyEngineer, UploadedAt = DateTime.Now
            });
        });
    }
}
