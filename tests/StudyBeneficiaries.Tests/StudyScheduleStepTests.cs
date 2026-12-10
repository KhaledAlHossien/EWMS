using System.Security.Claims;
using System.Text;
using Application.Common;
using Application.DTOs.Response;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Archives;
using Application.Features.CentralStudies.Archives.Commands.Confirm;
using Application.Features.CentralStudies.Archives.Queries.Get;
using Application.Features.CentralStudies.Attachments;
using Application.Features.CentralStudies.Drawings;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.Schedules;
using Application.Features.CentralStudies.Schedules.Commands.Approve;
using Application.Features.CentralStudies.Schedules.Commands.Return;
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
/// ما بعد اعتماد ضبط الجودة: مخطط التنفيذ الزمني (2026-12-03) — التخطيط وإدارة المشاريع يرفع PDF (وXML اختيارياً) ثم يؤكد،
/// وإدارة التصميم توافق عليه أو تعيده (2026-12-10) —،
/// ثم الطباعة والأرشفة (2026-12-05) — مكتبها يطبع المخططات ويؤكد فيُرسَل تسليم المشروع للتوقيع.
/// الملفات في مجلد مؤقت حقيقي (FileStore)، ويُقرأ XML كما سيُعرض.
/// </summary>
public sealed partial class StudyScheduleStepTests : IDisposable
{
    private const int ProjectManager = 22;
    private const int Planner = 27;
    private const int Architect = 28;
    private const int Archivist = 29;
    private const int ManagementSigner = 23;
    private const int Management = 30;
    private const int Architecture = 31;
    private const int Designer = 32;
    private const int Design = 33;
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
            new Department { Id = Architecture, BranchId = 5, Name = "المعماري" },
            new Department { Id = Design, BranchId = 5, Name = "إدارة التصميم" });
        var names = ManagerPermissions.Append(StudyPermissions.UploadSchedule).Append(StudyPermissions.ArchiveDrawings)
            .Append("SignStudyAsProjectManagement").Append(StudyPermissions.SignAsDesignManagement).ToArray();
        for (var i = 0; i < names.Length; i++) _db.Permissions.Add(new Permission { Id = i + 1, Name = names[i] });
        AddUser(ProjectManager, Management, "مدير المشروع", ManagerPermissions);
        AddUser(Planner, Management, "التخطيط", ["ViewStudyProjects", StudyPermissions.UploadSchedule]);
        AddUser(Architect, Architecture, "مهندس معماري", ["ViewStudyProjects"]);
        AddUser(Archivist, Management, "مكتب الطباعة والأرشفة", [StudyPermissions.ArchiveDrawings]);
        AddUser(ManagementSigner, Management, "إدارة المشاريع", ["SignStudyAsProjectManagement"]);
        AddUser(Designer, Design, "إدارة التصميم", ["ViewStudyProjects", StudyPermissions.SignAsDesignManagement]);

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
    public async Task The_schedule_is_uploaded_and_confirmed_after_quality_before_printing()
    {
        // قبل اعتماد الجودة: لا رفع
        await Assert.ThrowsAsync<InvalidOperationException>(() => Upload(Planner, StudyScheduleFileKind.Pdf, "plan.pdf", Pdf));
        SetPhase(StudyQualityPhase.QualityApproved);

        // لمن يملك الصلاحية وحده (مدير المشروع لا يرفع)
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Upload(ProjectManager, StudyScheduleFileKind.Pdf, "plan.pdf", Pdf));
        // الطباعة والأرشفة قبل المخطط مرفوضة، والتأكيد بلا ملف PDF مرفوض
        await Assert.ThrowsAsync<InvalidOperationException>(() => ConfirmArchive(Archivist));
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
        Assert.Equal("بانتظار موافقة إدارة التصميم على المخطط الزمني", submitted.QualityPhaseName);
        Assert.True(_db.Notifications.Any(n => n.UserId == ProjectManager));
        // إدارة التصميم تُدعى إلى المشروع، ومكتب الطباعة والأرشفة ينتظر موافقتها
        Assert.True(_db.Notifications.Any(n => n.UserId == Designer && n.RelatedEntityId == Project));
        Assert.False(_db.Notifications.Any(n => n.UserId == Archivist));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(Planner));   // مرة واحدة
        await Assert.ThrowsAsync<InvalidOperationException>(() => ConfirmArchive(Archivist));   // قبل موافقة إدارة التصميم

        // إدارة التصميم ترى المخطط وتقرّر؛ غيرها لا
        Assert.Equal(PrimaveraSample.TaskCount, (await Timeline(Designer)).TaskCount);
        var forDesigner = await Detail(Designer);
        Assert.True(forDesigner.CanViewSchedule && forDesigner.CanApproveSchedule && forDesigner.CanReturnSchedule);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ApproveSchedule(Planner));

        // الـ PDF بين يدي إدارة التصميم: لا يُستبدل حتى تعيده
        await Assert.ThrowsAsync<InvalidOperationException>(() => Upload(Planner, StudyScheduleFileKind.Pdf, "المخطط-2.pdf", Pdf));

        // تعيده بسبب: الخطوة 3، فيُستبدل الملف (سطر واحد لكل نوع) ويُؤكَّد من جديد
        Assert.False(new ReturnStudyScheduleCommandValidator().Validate(new ReturnStudyScheduleCommand(Project, " ")).IsValid);   // السبب إلزامي
        var returned = await ReturnSchedule(Designer, "ينقص مسار المرحلة الثانية");
        Assert.Equal((int)StudyQualityPhase.QualityApproved, returned.QualityPhase);
        Assert.Equal("ينقص مسار المرحلة الثانية", returned.ScheduleReturnReason);
        Assert.True(_db.Notifications.Any(n => n.UserId == Planner && n.Message.Contains("ينقص مسار المرحلة الثانية")));
        var oldKey = _db.StudyScheduleFiles.Single(f => f.Kind == StudyScheduleFileKind.Pdf).StorageKey;
        await Upload(Planner, StudyScheduleFileKind.Pdf, "المخطط-2.pdf", Pdf);
        var pdf = _db.StudyScheduleFiles.Single(f => f.Kind == StudyScheduleFileKind.Pdf);
        Assert.Equal("المخطط-2.pdf", pdf.FileName);
        Assert.NotEqual(oldKey, pdf.StorageKey);
        await Submit(Planner);

        var approved = await ApproveSchedule(Designer);
        Assert.Equal((int)StudyQualityPhase.ScheduleUploaded, approved.QualityPhase);
        Assert.Equal("إدارة التصميم", approved.ScheduleApprovedByName);
        Assert.Equal("بانتظار الطباعة والأرشفة", approved.QualityPhaseName);
        Assert.False(approved.CanApproveSchedule);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ApproveSchedule(Designer));   // مرة واحدة
        // مكتب الطباعة والأرشفة يُدعى إلى صفحته بعد الموافقة
        Assert.True(_db.Notifications.Any(n => n.UserId == Archivist && n.RelatedEntityType == StudyKit.ArchiveNotice && n.RelatedEntityId == Project));
        // ما وافقت عليه هو ما يُطبع: لا رفع بعدها
        Assert.False((await Detail(Planner)).CanUploadSchedule);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Upload(Planner, StudyScheduleFileKind.Xml, "x.xml", Encoding.UTF8.GetBytes(MsProjectSample.Xml)));

        await ConfirmArchive(Archivist);
        var detail = await Detail(Planner);
        Assert.False(detail.CanUploadSchedule);
        // بعد الطباعة والأرشفة لا يُستبدل المخطط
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
        // ويُضاف XML بعد التأكيد للعرض التفاعلي ما لم توافق إدارة التصميم
        var withXml = await Upload(Planner, StudyScheduleFileKind.Xml, "المخطط.xml", Encoding.UTF8.GetBytes(MsProjectSample.Xml));
        Assert.Equal(2, withXml.ScheduleFiles.Count);
        Assert.Equal("MS Project", (await Timeline(ProjectManager)).Format);

        await ApproveSchedule(Designer);
        var archived = await ConfirmArchive(Archivist);
        Assert.Equal((int)StudyQualityPhase.Archived, archived.QualityPhase);
    }

    [Fact]
    public async Task The_archive_office_prints_every_drawing_then_sends_the_handover_for_signing()
    {
        AddDrawings();
        SetPhase(StudyQualityPhase.ScheduleUploaded, scheduleApproved: true);

        // الصفحة لمن يرى المخططات ولمكتب الطباعة والأرشفة؛ من يرى المشروع وحده لا يراها
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Archive(Architect));
        var page = await Archive(Archivist);
        Assert.True(page.CanConfirm);
        Assert.Equal(2, page.Drawings.Count);
        // المعماري: ملفات آخر نسخة معتمدة، لا النسخة التي قيد الإعداد
        var architectural = page.Drawings.Single(d => d.Kind == (int)DrawingKind.Architectural);
        Assert.Equal("Draft-1", architectural.VersionLabel);
        Assert.Equal(["معماري-1.pdf"], architectural.Files.Select(f => f.FileName));
        // الإنشائي: ملفاته؛ PDF يُطبع وDWG يُنزَّل
        var structural = page.Drawings.Single(d => d.Kind == (int)DrawingKind.Structural);
        Assert.Equal([("إنشائي.pdf", true), ("إنشائي.dwg", false)], structural.Files.Select(f => (f.FileName, f.Previewable)));
        Assert.All(page.Drawings.SelectMany(d => d.Files), f => Assert.False(f.CanDelete));

        // يؤكد مكتب الطباعة والأرشفة وحده
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ConfirmArchive(ProjectManager));
        var archived = await ConfirmArchive(Archivist);
        Assert.Equal((int)StudyQualityPhase.Archived, archived.QualityPhase);
        Assert.Equal("مكتب الطباعة والأرشفة", archived.ArchivedByName);
        Assert.NotNull(archived.ArchivedAt);
        Assert.False(archived.CanConfirm);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ConfirmArchive(Archivist));   // مرة واحدة

        // تسليم المشروع للتوقيع تلقائياً: المركزية إدارة المشاريع ثم رئيس الفرع، ويُدعى أولهما إلى صفحة التسليم
        Assert.Equal([StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            _db.StudyApprovals.Where(a => a.ProjectId == Project).OrderBy(a => a.SortOrder).Select(a => a.SignerRole));
        Assert.True(_db.Notifications.Any(n => n.UserId == ManagementSigner && n.RelatedEntityType == StudyKit.HandoverNotice));

        // ما طُبع هو ما يُسلَّم: المخططات مقفلة حتى يُرفض التسليم
        var project = _db.StudyProjects.Single(p => p.Id == Project);
        Assert.False(StudyDrawingSupport.IsOpen(project));
        Assert.Throws<InvalidOperationException>(() => StudyDrawingSupport.EnsureOpen(project));
        project.QualityPhase = StudyQualityPhase.Execution;   // رفض التسليم يعيده إلى الأقسام
        Assert.True(StudyDrawingSupport.IsOpen(project));
    }

    [Fact]
    public void The_archive_office_sees_drawing_files_without_the_drawings_permission()
    {
        var archivist = ViewerWith(Management, StudyPermissions.ArchiveDrawings);
        var drawingOwner = new AttachmentOwner(StudyEntityType.Drawing, 1, 1, 5, StudyPermissions.ViewDrawings, StudyPermissions.EditDrawing,
            false, Architecture, AltViewPermission: StudyPermissions.ArchiveDrawings);
        Assert.True(StudyAttachmentSupport.CanView(archivist, drawingOwner));
        Assert.False(StudyAttachmentSupport.CanView(archivist, drawingOwner with { BranchId = 6 }));        // فرع آخر
        Assert.False(StudyAttachmentSupport.CanView(archivist, drawingOwner with { AltViewPermission = null }));
        Assert.False(StudyAttachmentSupport.CanEdit(archivist, drawingOwner));

        Assert.True(StudyArchiveRules.CanView(archivist, 5));
        Assert.True(StudyArchiveRules.CanConfirm(archivist, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, true));
        Assert.False(StudyArchiveRules.CanConfirm(archivist, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, false));
        Assert.False(StudyArchiveRules.CanConfirm(archivist, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, true));
        Assert.False(StudyArchiveRules.CanConfirm(archivist, 5, StudyProjectStatus.Suspended, StudyQualityPhase.ScheduleUploaded, true));
        Assert.False(StudyArchiveRules.CanConfirm(ViewerWith(Management, StudyPermissions.ViewDrawings), 5,
            StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, true));
    }

    [Fact]
    public void The_printed_architectural_version_is_the_latest_approved_one()
    {
        ArchitecturalVersion V(int n, DrawingStatus s) => new() { VersionNumber = n, Status = s };
        Assert.Equal(2, StudyArchiveRules.PrintedVersion([V(1, DrawingStatus.Approved), V(2, DrawingStatus.Approved), V(3, DrawingStatus.Rejected)])!.VersionNumber);
        Assert.Equal(2, StudyArchiveRules.PrintedVersion([V(1, DrawingStatus.InPreparation), V(2, DrawingStatus.Rejected)])!.VersionNumber);
        Assert.Null(StudyArchiveRules.PrintedVersion([]));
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
        Assert.False(StudyScheduleRules.CanUpload(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.Archived, false));
        Assert.False(StudyScheduleRules.CanUpload(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, true));
        Assert.False(StudyScheduleRules.CanUpload(architect, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, false));
        Assert.False(StudyScheduleRules.CanUpload(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, false, scheduleApproved: true));

        // إدارة التصميم ترى المخطط وتقرّر في الخطوة 4 قبل موافقتها، في فرعها
        var designer = ViewerWith(Design, "ViewStudyProjects", StudyPermissions.SignAsDesignManagement);
        Assert.True(StudyScheduleRules.CanView(designer, 5, viewsFullProject: false));
        Assert.True(StudyScheduleRules.CanDecide(designer, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, false, false));
        Assert.False(StudyScheduleRules.CanDecide(designer, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, true, false));
        Assert.False(StudyScheduleRules.CanDecide(designer, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, false, false));
        Assert.False(StudyScheduleRules.CanDecide(designer, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, false, true));
        Assert.False(StudyScheduleRules.CanDecide(designer, 6, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, false, false));
        Assert.False(StudyScheduleRules.CanDecide(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, false, false));

        Assert.True(StudyScheduleRules.CanSubmit(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, hasPdf: true));
        Assert.False(StudyScheduleRules.CanSubmit(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, hasPdf: false));
        Assert.False(StudyScheduleRules.CanSubmit(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, hasPdf: true));

        Assert.True(StudyScheduleRules.IsHandoverPending([StudyDecision.Approved, StudyDecision.Pending]));
        Assert.False(StudyScheduleRules.IsHandoverPending([StudyDecision.Rejected, StudyDecision.Pending]));
        Assert.False(StudyScheduleRules.IsHandoverPending([]));
    }

    /// <summary>أصغر PDF يقبله فحص المحتوى (التوقيع %PDF-)</summary>
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF\n");

    private void SetPhase(StudyQualityPhase phase, bool scheduleApproved = false)
    {
        var project = _db.StudyProjects.Single(p => p.Id == Project);
        project.QualityPhase = phase;
        project.ScheduleApprovedAt = scheduleApproved ? DateTime.Now : null;
        _db.SaveChanges();
    }

    private async Task<StudyProjectDto> ApproveSchedule(int user)
    {
        var kit = Kit(user);
        return await new ApproveStudyScheduleCommandHandler(new StudyProjectService(_db), new UserSignatureService(_db), kit, ProjectSupport(kit), Schedule(kit))
            .Handle(new ApproveStudyScheduleCommand(Project), default);
    }

    private async Task<StudyProjectDto> ReturnSchedule(int user, string reason)
    {
        var kit = Kit(user);
        return await new ReturnStudyScheduleCommandHandler(new StudyProjectService(_db), kit, ProjectSupport(kit), Schedule(kit))
            .Handle(new ReturnStudyScheduleCommand(Project, reason), default);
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

    private async Task<StudyProjectArchiveDto> ConfirmArchive(int user)
    {
        var kit = Kit(user);
        return await new ConfirmStudyProjectArchiveCommandHandler(new StudyProjectService(_db), new StudyApprovalService(_db), kit, ProjectSupport(kit),
                ArchiveSupport(kit))
            .Handle(new ConfirmStudyProjectArchiveCommand(Project), default);
    }

    private async Task<StudyProjectArchiveDto> Archive(int user)
    {
        var kit = Kit(user);
        return await new GetStudyProjectArchiveQueryHandler(kit, ArchiveSupport(kit)).Handle(new GetStudyProjectArchiveQuery(Project), default);
    }

    private async Task<StudyProjectDto> Detail(int user)
    {
        var kit = Kit(user);
        return await ProjectSupport(kit).DetailAsync(Project, await kit.ViewerAsync());
    }

    private StudyArchiveSupport ArchiveSupport(StudyKit kit) =>
        new(new StudyDrawingService(_db), new StudyAttachmentService(_db), kit, ProjectSupport(kit));

    /// <summary>إنشائي معتمد بملفي PDF وDWG، ومعماري بنسخة معتمدة (Draft-1) وأخرى قيد الإعداد (Draft-2) لكل منهما ملف</summary>
    private void AddDrawings()
    {
        _db.StudyAttachmentTypes.Add(new StudyAttachmentType { Id = 1, Name = "مخطط", IsActive = true });
        _db.ProjectDrawings.AddRange(
            new StructuralDrawing
            {
                Id = 50, ProjectId = Project, DepartmentId = Architecture, PreparedByUserId = Architect, Name = "الإنشائي",
                DrawingNumber = "S-01", DrawingDate = DateTime.Today, Status = DrawingStatus.Approved, CreatedAt = DateTime.Now
            },
            new ArchitecturalDrawing
            {
                Id = 51, ProjectId = Project, DepartmentId = Architecture, PreparedByUserId = Architect, Name = "المعماري",
                DrawingNumber = "A-01", DrawingDate = DateTime.Today, Status = DrawingStatus.Approved, CreatedAt = DateTime.Now
            });
        _db.ArchitecturalVersions.AddRange(
            new ArchitecturalVersion { Id = 61, DrawingId = 51, CreatedByUserId = Architect, VersionNumber = 1, VersionDate = DateTime.Today, Status = DrawingStatus.Approved },
            new ArchitecturalVersion { Id = 62, DrawingId = 51, CreatedByUserId = Architect, VersionNumber = 2, VersionDate = DateTime.Today, Status = DrawingStatus.InPreparation });
        var at = DateTime.Now.AddHours(-1);
        StudyAttachment File(int id, string name, string type, int? drawing = null, int? version = null) => new()
        {
            Id = id, DrawingId = drawing, VersionId = version, AttachmentTypeId = 1, UploadedByUserId = Architect, FileName = name,
            ContentType = type, Size = 10, StorageKey = $"studies/projects/{Project}/{id:D32}", UploadedAt = at.AddMinutes(id)
        };
        _db.StudyAttachments.AddRange(
            File(1, "إنشائي.pdf", "application/pdf", drawing: 50),
            File(2, "إنشائي.dwg", "application/acad", drawing: 50),
            File(3, "معماري-1.pdf", "application/pdf", version: 61),
            File(4, "معماري-2.pdf", "application/pdf", version: 62));
        _db.SaveChanges();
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
