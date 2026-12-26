using System.Security.Claims;
using System.Text;
using Application.Common;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Archives;
using Application.Features.CentralStudies.Archives.Commands.Confirm;
using Application.Features.CentralStudies.Archives.Queries.Get;
using Application.Features.CentralStudies.Attachments;
using Application.Features.CentralStudies.Drawings;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.Projects.Commands.ConfirmHandover;
using Application.Features.CentralStudies.QualityReports;
using Application.Features.CentralStudies.Schedules;
using Application.Features.CentralStudies.Schedules.Commands.Approve;
using Application.Features.CentralStudies.Schedules.Commands.Return;
using Application.Features.CentralStudies.Schedules.Commands.Submit;
using Application.Features.CentralStudies.Schedules.Commands.Upload;
using Application.Features.CentralStudies.Schedules.Queries.GetTimeline;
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
using Domain.Enums.Notifications;
using Infrastructure.Files;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Infrastructure.Persistence.Repositories.Identity;
using Infrastructure.Persistence.Repositories.Notifications;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// ما بعد اعتماد ضبط الجودة: الجدول الزمني لتنفيذ المشروع (2026-12-03) — التخطيط وإدارة المشاريع يرفع PDF (وXML اختيارياً) ثم يؤكد،
/// ثم تواقيع اعتماده بحسب المسار (2026-12-10: المركزية إدارة التصميم ← إدارة المشاريع ← رئيس الفرع، والجغرافي ضبط الجودة ←
/// التنسيق والارتباط ← إدارة المشاريع ← رئيس الفرع) وأي رفض يعيده إلى التخطيط —،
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
    private const int BranchHead = 24;
    private const int QualitySigner = 25;
    private const int CoordinationSigner = 26;
    private const int DiwanClerk = 20;
    private const int Quality = 34;
    private const int Coordination = 35;
    private const int Management = 30;
    private const int Architecture = 31;
    private const int Designer = 32;
    private const int Design = 33;
    private const int Project = 1;
    private const int Follower = 36;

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
            new Department { Id = Design, BranchId = 5, Name = "إدارة التصميم" },
            new Department { Id = Quality, BranchId = 5, Name = "ضبط الجودة" },
            new Department { Id = Coordination, BranchId = 5, Name = "التنسيق والارتباط" });
        var names = ManagerPermissions.Append(StudyPermissions.UploadSchedule).Append(StudyPermissions.ArchiveDrawings)
            .Append("SignStudyAsProjectManagement").Append(StudyPermissions.SignAsDesignManagement)
            .Append("SignStudyAsBranchHead").Append(StudyPermissions.SignAsQualityControl).Append("SignStudyAsCoordination").Append(StudyPermissions.ConfirmHandover).Append(StudyPermissions.FollowProjects).ToArray();
        for (var i = 0; i < names.Length; i++) _db.Permissions.Add(new Permission { Id = i + 1, Name = names[i] });
        AddUser(ProjectManager, Management, "مدير المشروع", ManagerPermissions);
        AddUser(Planner, Management, "التخطيط", ["ViewStudyProjects", StudyPermissions.UploadSchedule]);
        AddUser(Architect, Architecture, "مهندس معماري", ["ViewStudyProjects"]);
        AddUser(Archivist, Management, "مكتب الطباعة والأرشفة", [StudyPermissions.ArchiveDrawings]);
        AddUser(ManagementSigner, Management, "إدارة المشاريع", ["ViewStudyProjects", "SignStudyAsProjectManagement"]);
        AddUser(BranchHead, Management, "رئيس الفرع", ["ViewStudyProjects", "SignStudyAsBranchHead"]);
        AddUser(QualitySigner, Quality, "ضبط الجودة", ["ViewStudyProjects", StudyPermissions.SignAsQualityControl]);
        AddUser(CoordinationSigner, Coordination, "التنسيق والارتباط", ["ViewStudyProjects", "SignStudyAsCoordination"]);
        AddUser(Designer, Design, "إدارة التصميم", ["ViewStudyProjects", StudyPermissions.SignAsDesignManagement]);
        AddUser(DiwanClerk, Management, "الديوان", ["ViewStudyProjects", StudyPermissions.ConfirmHandover]);
        AddUser(Follower, Management, "متابع إدارة المشاريع", ["ViewStudyProjects", StudyPermissions.FollowProjects]);

        _db.StudyBranches.Add(new StudyBranch { Id = 1, BranchId = 5, Code = 0, Name = "المركزية", Track = StudyTrack.Full, IsActive = true });
        _db.StudyRequests.Add(new StudyRequest
        {
            Id = Project,
            BranchId = 5,
            StudyBranchId = 1,
            CreatedByUserId = ProjectManager,
            RequestNumber = "R1",
            RequestDate = DateTime.Today,
            Status = StudyDocumentStatus.Approved,
            CreatedAt = DateTime.Now
        });
        _db.StudyProjects.Add(new StudyProject
        {
            Id = Project,
            RequestId = Project,
            BranchId = 5,
            ManagerUserId = ProjectManager,
            CreatedByUserId = ProjectManager,
            Code = "P1",
            Name = "تأهيل مدرسة",
            PlannedStartDate = DateTime.Today,
            PlannedEndDate = DateTime.Today.AddMonths(3),
            Status = StudyProjectStatus.Running,
            QualityPhase = StudyQualityPhase.Execution,
            CreatedAt = DateTime.Now
        });
        // مرحلة عمل مغلقة: المشروع جاهز للإنجاز من جهة المراحل
        _db.ProjectStages.Add(new ProjectStage
        {
            Id = 10,
            ProjectId = Project,
            Name = "المخططات",
            SortOrder = 1,
            Weight = 100,
            Status = StudyStageStatus.Closed,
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
        Assert.False(afterPdf.CanSubmitSchedule);   // الملفان إلزاميان: الـ PDF وحده لا يكفي
        await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(Planner));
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
        Assert.Equal("بانتظار اعتماد الجدول الزمني لتنفيذ المشروع", submitted.QualityPhaseName);
        Assert.True(_db.Notifications.Any(n => n.UserId == ProjectManager));
        // سطور المركزية بالترتيب، ويُدعى أولها (إدارة التصميم) وحده؛ مكتب الطباعة والأرشفة ينتظر اكتمالها
        Assert.Equal([StudySignerRole.DesignManagement, StudySignerRole.ProjectManagement, StudySignerRole.BranchHead], ScheduleRoles());
        Assert.True(_db.Notifications.Any(n => n.UserId == Designer && n.Type == NotificationType.StudyApprovalRequested && n.RelatedEntityId == Project));
        Assert.False(_db.Notifications.Any(n => n.UserId == ManagementSigner || n.UserId == BranchHead));
        Assert.False(_db.Notifications.Any(n => n.UserId == Archivist));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(Planner));   // مرة واحدة
        await Assert.ThrowsAsync<InvalidOperationException>(() => ConfirmArchive(Archivist));   // قبل اكتمال التواقيع

        // إدارة التصميم ترى المخطط وتقرّر أولاً؛ إدارة المشاريع تنتظر دورها، ومن لا صفة له لا يوقّع
        Assert.Equal(PrimaveraSample.TaskCount, (await Timeline(Designer)).TaskCount);
        var forDesigner = await Detail(Designer);
        Assert.True(forDesigner.CanViewSchedule && forDesigner.CanApproveSchedule && forDesigner.CanReturnSchedule);
        Assert.Equal(3, forDesigner.ScheduleApprovals.Count);
        Assert.False((await Detail(ManagementSigner)).CanApproveSchedule);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ApproveSchedule(ManagementSigner));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ApproveSchedule(Planner));

        // الـ PDF قيد التوقيع: لا يُستبدل حتى يُعاد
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
        // التأكيد الجديد يبدأ التواقيع من أولها
        Assert.All(ScheduleRows(), r => Assert.Equal(StudyDecision.Pending, r.Decision));

        var first = await ApproveSchedule(Designer);
        Assert.Null(first.ScheduleApprovedAt);   // ما زال بانتظار إدارة المشاريع ثم رئيس الفرع
        Assert.False(first.CanApproveSchedule);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ApproveSchedule(Designer));   // لا يوقّع مرتين
        Assert.True(_db.Notifications.Any(n => n.UserId == ManagementSigner && n.Type == NotificationType.StudyApprovalRequested));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ApproveSchedule(BranchHead));   // قبل إدارة المشاريع
        await ApproveSchedule(ManagementSigner);
        Assert.False(_db.Notifications.Any(n => n.UserId == Archivist));
        var approved = await ApproveSchedule(BranchHead);
        Assert.Equal((int)StudyQualityPhase.ScheduleUploaded, approved.QualityPhase);
        Assert.Equal("رئيس الفرع", approved.ScheduleApprovedByName);
        Assert.Equal("بانتظار الطباعة والأرشفة", approved.QualityPhaseName);
        Assert.False(approved.CanApproveSchedule);
        Assert.All(ScheduleRows(), r => Assert.Equal(StudyDecision.Approved, r.Decision));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ApproveSchedule(BranchHead));   // اكتمل الاعتماد
        // مكتب الطباعة والأرشفة يُدعى إلى صفحته بعد الاعتماد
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
    public async Task Both_files_are_required_and_the_xml_can_be_replaced_before_the_signatures_end()
    {
        SetPhase(StudyQualityPhase.QualityApproved);
        await Upload(Planner, StudyScheduleFileKind.Pdf, "المخطط.pdf", Pdf);
        var pdfOnly = await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(Planner));
        Assert.Equal(StudyScheduleRules.BothFilesRequired, pdfOnly.Message);

        await Upload(Planner, StudyScheduleFileKind.Xml, "المخطط.xml", Encoding.UTF8.GetBytes(PrimaveraSample.Xml));
        var submitted = await Submit(Planner);
        Assert.Equal((int)StudyQualityPhase.ScheduleUploaded, submitted.QualityPhase);
        Assert.Equal(2, submitted.ScheduleFiles.Count);
        // ويُستبدل الـ XML بعد التأكيد ما لم يكتمل الاعتماد
        var withXml = await Upload(Planner, StudyScheduleFileKind.Xml, "المخطط-2.xml", Encoding.UTF8.GetBytes(MsProjectSample.Xml));
        Assert.Equal(2, withXml.ScheduleFiles.Count);
        Assert.Equal("MS Project", (await Timeline(ProjectManager)).Format);

        await ApproveCentralChain();
        var archived = await ConfirmArchive(Archivist);
        Assert.Equal((int)StudyQualityPhase.Archived, archived.QualityPhase);
    }

    [Fact]
    public async Task A_regional_schedule_is_signed_by_quality_coordination_management_then_the_branch_head()
    {
        _db.StudyBranches.Single().Track = StudyTrack.Coordination;
        _db.SaveChanges();
        SetPhase(StudyQualityPhase.QualityApproved);
        await UploadBoth();
        await Submit(Planner);

        Assert.Equal([StudySignerRole.QualityControl, StudySignerRole.Coordination, StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            ScheduleRoles());
        // إدارة التصميم لا توقّع الجغرافي، ولا ترى المخطط إلا بصلاحية أخرى
        Assert.False((await Detail(Designer)).CanApproveSchedule);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ApproveSchedule(Designer));
        Assert.True(_db.Notifications.Any(n => n.UserId == QualitySigner && n.Type == NotificationType.StudyApprovalRequested));
        Assert.True((await Detail(QualitySigner)).CanViewSchedule);

        // رفض في منتصف السلسلة (من التوقيع العام StudyApprovals/Decide): يعود إلى التخطيط بسببه
        await ApproveSchedule(QualitySigner);
        await ApproveSchedule(CoordinationSigner);
        var managementRow = ScheduleRows().Single(r => r.SignerRole == StudySignerRole.ProjectManagement);
        await TestDecider.Of(_db, Kit(ManagementSigner)).DecideAsync(managementRow.Id, StudyDecision.Rejected, "تواريخ المرحلة الثانية متداخلة");
        _db.ChangeTracker.Clear();
        var returned = await Detail(Planner);
        Assert.Equal((int)StudyQualityPhase.QualityApproved, returned.QualityPhase);
        Assert.Equal("تواريخ المرحلة الثانية متداخلة", returned.ScheduleReturnReason);
        Assert.True(_db.Notifications.Any(n => n.UserId == Planner && n.Message.Contains("تواريخ المرحلة الثانية متداخلة")));
        Assert.False(_db.Notifications.Any(n => n.UserId == BranchHead));

        // تأكيد جديد: السلسلة من أولها حتى رئيس الفرع
        await Upload(Planner, StudyScheduleFileKind.Pdf, "المخطط-2.pdf", Pdf);
        await Submit(Planner);
        foreach (var signer in new[] { QualitySigner, CoordinationSigner, ManagementSigner }) await ApproveSchedule(signer);
        var approved = await ApproveSchedule(BranchHead);
        Assert.NotNull(approved.ScheduleApprovedAt);
        Assert.True(_db.Notifications.Any(n => n.UserId == Archivist && n.RelatedEntityType == StudyKit.ArchiveNotice));
        Assert.Equal((int)StudyQualityPhase.Archived, (await ConfirmArchive(Archivist)).QualityPhase);
    }

    [Fact]
    public void The_schedule_signers_depend_on_the_track()
    {
        Assert.Equal([StudySignerRole.DesignManagement, StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            StudyRules.RequiredSigners(StudyEntityType.ExecutionSchedule, StudyTrack.Full));
        Assert.Equal([StudySignerRole.QualityControl, StudySignerRole.Coordination, StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            StudyRules.RequiredSigners(StudyEntityType.ExecutionSchedule, StudyTrack.Coordination));
        Assert.All(StudyRules.BuildApprovalRows(StudyEntityType.ExecutionSchedule, 7, StudyTrack.Coordination),
            r => Assert.True(r.ScheduleProjectId == 7 && r.ProjectId == null));
        // كل موقّع يرى المخطط ليقرّر
        foreach (var role in StudyScheduleRules.Signers)
            Assert.True(StudyScheduleRules.CanView(ViewerWith(Management, "ViewStudyProjects", StudyRules.SignPermission(role)), 5, viewsFullProject: false));
    }

    [Fact]
    public async Task The_archive_office_prints_every_drawing_then_the_diwan_confirms_the_handover()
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

        // التسليم بتأكيد واحد (2026-12-10): لا سطور توقيع، ويُشعَر من يملك تأكيد التسليم (الديوان والتنسيق والارتباط)
        Assert.False(_db.StudyApprovals.Any(a => a.ProjectId == Project));
        Assert.True(_db.Notifications.Any(n => n.UserId == DiwanClerk && n.RelatedEntityType == StudyKit.HandoverNotice && n.RelatedEntityId == Project));
        Assert.False(_db.Notifications.Any(n => n.RelatedEntityType == StudyKit.HandoverNotice && (n.UserId == ManagementSigner || n.UserId == BranchHead)));

        // ما طُبع هو ما يُسلَّم: المخططات مقفلة
        var project = _db.StudyProjects.Single(p => p.Id == Project);
        Assert.False(StudyDrawingSupport.IsOpen(project));
        Assert.Throws<InvalidOperationException>(() => StudyDrawingSupport.EnsureOpen(project));

        // التأكيد للديوان أو التنسيق والارتباط فقط، لا لرئيس الفرع ولا لإدارة المشاريع
        Assert.True((await Detail(DiwanClerk)).CanConfirmHandover);
        Assert.False((await Detail(BranchHead)).CanConfirmHandover);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ConfirmHandover(BranchHead));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ConfirmHandover(ManagementSigner));
        var done = await ConfirmHandover(DiwanClerk);
        Assert.Equal((int)StudyProjectStatus.Completed, done.Status);
        Assert.Equal("الديوان", done.HandedOverByName);
        Assert.NotNull(done.HandedOverAt);
        Assert.NotNull(done.ActualEndDate);
        Assert.False(done.CanConfirmHandover);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ConfirmHandover(DiwanClerk));   // مرة واحدة
        Assert.True(_db.Notifications.Any(n => n.UserId == ProjectManager && n.Title == "سُلِّم مشروع دراسات"));
    }

    [Fact]
    public async Task The_handover_is_confirmed_only_after_printing_and_archiving()
    {
        SetPhase(StudyQualityPhase.ScheduleUploaded, scheduleApproved: true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ConfirmHandover(DiwanClerk));
        Assert.False((await Detail(DiwanClerk)).CanConfirmHandover);

        // التنسيق والارتباط يؤكد أيضاً، ولأي مسار (المشروع هنا مركزي)
        var coordinator = ViewerWith(Coordination, StudyPermissions.ConfirmHandover);
        Assert.True(StudyArchiveRules.CanConfirmHandover(coordinator, 5, StudyProjectStatus.Running, StudyQualityPhase.Archived));
        Assert.False(StudyArchiveRules.CanConfirmHandover(coordinator, 6, StudyProjectStatus.Running, StudyQualityPhase.Archived));  // فرع آخر
        Assert.False(StudyArchiveRules.CanConfirmHandover(coordinator, 5, StudyProjectStatus.Suspended, StudyQualityPhase.Archived));
        Assert.False(StudyArchiveRules.CanConfirmHandover(coordinator, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded));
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

        // إدارة التصميم ترى المخطط لتوقّعه، في فرعها
        var designer = ViewerWith(Design, "ViewStudyProjects", StudyPermissions.SignAsDesignManagement);
        Assert.True(StudyScheduleRules.CanView(designer, 5, viewsFullProject: false));
        Assert.False(StudyScheduleRules.CanView(designer, 6, viewsFullProject: false));

        Assert.True(StudyScheduleRules.CanSubmit(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, hasFiles: true));
        Assert.False(StudyScheduleRules.CanSubmit(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.QualityApproved, hasFiles: false));
        Assert.False(StudyScheduleRules.CanSubmit(planner, 5, StudyProjectStatus.Running, StudyQualityPhase.ScheduleUploaded, hasFiles: true));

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
        try
        {
            return await new ApproveStudyScheduleCommandHandler(TestDecider.Of(_db, kit), kit, ProjectSupport(kit), Schedule(kit))
                .Handle(new ApproveStudyScheduleCommand(Project), default);
        }
        finally { _db.ChangeTracker.Clear(); }
    }

    private async Task<StudyProjectDto> ReturnSchedule(int user, string reason)
    {
        var kit = Kit(user);
        try
        {
            return await new ReturnStudyScheduleCommandHandler(TestDecider.Of(_db, kit), kit, ProjectSupport(kit), Schedule(kit))
                .Handle(new ReturnStudyScheduleCommand(Project, reason), default);
        }
        finally { _db.ChangeTracker.Clear(); }
    }

    /// <summary>تواقيع المركزية كاملة: إدارة التصميم ثم إدارة المشاريع ثم رئيس الفرع</summary>
    private async Task ApproveCentralChain()
    {
        foreach (var signer in new[] { Designer, ManagementSigner, BranchHead }) await ApproveSchedule(signer);
    }

    private List<StudyApproval> ScheduleRows() =>
        _db.StudyApprovals.AsNoTracking().Where(a => a.ScheduleProjectId == Project).OrderBy(a => a.SortOrder).ToList();

    private List<StudySignerRole> ScheduleRoles() => ScheduleRows().Select(r => r.SignerRole).ToList();

    /// <summary>ملفا الجدول الإلزاميان: PDF ثم XML.</summary>
    private async Task UploadBoth()
    {
        await Upload(Planner, StudyScheduleFileKind.Pdf, "plan.pdf", Pdf);
        await Upload(Planner, StudyScheduleFileKind.Xml, "plan.xml", Encoding.UTF8.GetBytes(MsProjectSample.Xml));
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
        return await new SubmitStudyScheduleCommandHandler(new StudyProjectService(_db), kit, ProjectSupport(kit), Schedule(kit))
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

    private async Task<StudyProjectDto> ConfirmHandover(int user)
    {
        var kit = Kit(user);
        return await new ConfirmStudyProjectHandoverCommandHandler(new StudyProjectService(_db), kit, ProjectSupport(kit), Schedule(kit),
                TestDecider.Supervision(_db))
            .Handle(new ConfirmStudyProjectHandoverCommand(Project), default);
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
        new(new StudyDrawingService(_db), new StudyAttachmentService(_db), kit, ProjectSupport(kit), new StudyQualityReportSupport(new StudyProjectService(_db), kit));

    /// <summary>إنشائي معتمد بملفي PDF وDWG، ومعماري بنسخة معتمدة (Draft-1) وأخرى قيد الإعداد (Draft-2) لكل منهما ملف</summary>
    private void AddDrawings()
    {
        _db.StudyAttachmentTypes.Add(new StudyAttachmentType { Id = 1, Name = "مخطط", IsActive = true });
        _db.ProjectDrawings.AddRange(
            new StructuralDrawing
            {
                Id = 50,
                ProjectId = Project,
                DepartmentId = Architecture,
                PreparedByUserId = Architect,
                Name = "الإنشائي",
                DrawingNumber = "S-01",
                DrawingDate = DateTime.Today,
                Status = DrawingStatus.Approved,
                CreatedAt = DateTime.Now
            },
            new ArchitecturalDrawing
            {
                Id = 51,
                ProjectId = Project,
                DepartmentId = Architecture,
                PreparedByUserId = Architect,
                Name = "المعماري",
                DrawingNumber = "A-01",
                DrawingDate = DateTime.Today,
                Status = DrawingStatus.Approved,
                CreatedAt = DateTime.Now
            });
        _db.ArchitecturalVersions.AddRange(
            new ArchitecturalVersion { Id = 61, DrawingId = 51, CreatedByUserId = Architect, VersionNumber = 1, VersionDate = DateTime.Today, Status = DrawingStatus.Approved },
            new ArchitecturalVersion { Id = 62, DrawingId = 51, CreatedByUserId = Architect, VersionNumber = 2, VersionDate = DateTime.Today, Status = DrawingStatus.InPreparation });
        var at = DateTime.Now.AddHours(-1);
        StudyAttachment File(int id, string name, string type, int? drawing = null, int? version = null) => new()
        {
            Id = id,
            DrawingId = drawing,
            VersionId = version,
            AttachmentTypeId = 1,
            UploadedByUserId = Architect,
            FileName = name,
            ContentType = type,
            Size = 10,
            StorageKey = $"studies/projects/{Project}/{id:D32}",
            UploadedAt = at.AddMinutes(id)
        };
        _db.StudyAttachments.AddRange(
            File(1, "إنشائي.pdf", "application/pdf", drawing: 50),
            File(2, "إنشائي.dwg", "application/acad", drawing: 50),
            File(3, "معماري-1.pdf", "application/pdf", version: 61),
            File(4, "معماري-2.pdf", "application/pdf", version: 62));
        _db.SaveChanges();
    }

    private StudyProjectSupport ProjectSupport(StudyKit kit) => new(new StudyProjectService(_db), new StudyStageService(_db), kit, new StudyQualityReportSupport(new StudyProjectService(_db), kit));

    private StudyScheduleSupport Schedule(StudyKit kit) => TestDecider.Schedule(_db, kit);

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
            Id = id,
            RoleId = id,
            BranchId = 5,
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
