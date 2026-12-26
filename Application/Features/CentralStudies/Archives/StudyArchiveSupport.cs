using Application.Common;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Archives
{
    /// <summary>ما تتشاركه عمليات الطباعة والأرشفة: تحميل المشروع بحدّ الرؤية وبناء الصفحة (المخططات وملفاتها وتقرير ضبط الجودة)</summary>
    public class StudyArchiveSupport
    {
        private readonly IStudyDrawingService _drawings;
        private readonly IStudyAttachmentService _attachments;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly QualityReports.StudyQualityReportSupport _reports;

        public StudyArchiveSupport(IStudyDrawingService drawings, IStudyAttachmentService attachments, StudyKit kit, StudyProjectSupport projects,
            QualityReports.StudyQualityReportSupport reports)
        {
            _reports = reports;
            _drawings = drawings;
            _attachments = attachments;
            _kit = kit;
            _projects = projects;
        }

        /// <summary>المشروع (فرعه أولاً) لمن يرى صفحة الطباعة والأرشفة، وإلا 403</summary>
        public async Task<StudyProject> LoadForViewAsync(int projectId, Viewer viewer)
        {
            var project = await _projects.LoadAsync(projectId, viewer);
            if (!StudyArchiveRules.CanView(viewer, project.BranchId))
                throw new UnauthorizedAccessException("لا تملك صلاحية عرض مخططات هذا المشروع");
            return project;
        }

        public async Task<StudyProjectArchiveDto> DetailAsync(StudyProject project, Viewer viewer)
        {
            var track = StudyRules.TrackOf(project.Request);
            var dto = new StudyProjectArchiveDto
            {
                ProjectId = project.Id,
                Code = project.Code,
                Name = project.Name,
                Status = (int)project.Status,
                StatusName = StudyRules.Name(project.Status),
                QualityPhase = (int)project.QualityPhase,
                QualityPhaseName = StudyRules.Name(project.QualityPhase, project.ScheduleApprovedAt != null, project.QualityApprovedAt != null),
                Track = (int)track,
                TrackName = StudyRules.Name(track),
                StudyBranchName = project.Request?.StudyBranch?.Name ?? string.Empty,
                ManagerName = StudyRules.ManagerDisplay(project.Manager?.FullName, project.ExternalManagerName),
                ExternalManagerName = project.ExternalManagerName,
                ScheduleSubmittedAt = project.ScheduleSubmittedAt,
                ScheduleSubmittedByName = project.ScheduleSubmittedBy?.FullName,
                ScheduleApprovedAt = project.ScheduleApprovedAt,
                ScheduleApprovedByName = project.ScheduleApprovedBy?.FullName,
                ArchivedAt = project.ArchivedAt,
                ArchivedByName = project.ArchivedBy?.FullName,
                CanConfirm = StudyArchiveRules.CanConfirm(viewer, project.BranchId, project.Status, project.QualityPhase, project.ScheduleApprovedAt != null),
                Chain = await _kit.ChainAsync(project.RequestId),
                // تقرير ضبط الجودة المعتمد (جولة الاعتماد = الجولة الحالية) يُطبع ويُؤرشف مع المخططات (2026-12-10)
                QualityApprovedAt = project.QualityApprovedAt,
                QualityApprovedByName = project.QualityApprovedBy?.FullName,
                QualityReport = await _reports.CurrentDtoAsync(project),
                Drawings = await DrawingsAsync(project.Id, withRejected: true)
            };
            return dto;
        }

        /// <summary>
        /// مخططات المشروع بملفاتها، وللمعماري ملفات نسخته التي تُطبع (StudyArchiveRules.PrintedVersion). لصفحة الطباعة والأرشفة،
        /// ولملف الدراسة في فرع الإشراف الهندسي (withRejected = false: بلا المرفوض من المخططات والنسخ، كما في تنزيلها المضغوط).
        /// </summary>
        public async Task<List<StudyArchiveDrawingDto>> DrawingsAsync(int projectId, bool withRejected)
        {
            bool Shown(DrawingStatus status) => withRejected || status != DrawingStatus.Rejected;
            var drawings = (await _drawings.GetByProjectAsync(projectId, null)).Where(d => Shown(d.Status)).ToList();
            var versions = (await _drawings.GetVersionsOfProjectAsync(projectId)).Where(v => Shown(v.Status)).ToLookup(v => v.DrawingId);
            var printed = drawings.Where(d => d.Kind == DrawingKind.Architectural)
                .Select(d => StudyArchiveRules.PrintedVersion(versions[d.Id])).OfType<ArchitecturalVersion>()
                .ToDictionary(v => v.DrawingId);
            var files = await _attachments.GetForDrawingsAsync(drawings.Select(d => d.Id).ToList(), printed.Values.Select(v => v.Id).ToList());

            var rows = new List<StudyArchiveDrawingDto>();
            foreach (var d in drawings)
            {
                printed.TryGetValue(d.Id, out var version);
                rows.Add(new StudyArchiveDrawingDto
                {
                    Id = d.Id,
                    Kind = (int)d.Kind,
                    KindName = StudyRules.Name(d.Kind),
                    Name = d.Name,
                    DrawingNumber = d.DrawingNumber,
                    DrawingDate = d.DrawingDate,
                    DepartmentName = d.Department?.Name ?? string.Empty,
                    Status = (int)d.Status,
                    StatusName = StudyRules.Name(d.Status),
                    VersionId = version?.Id,
                    VersionLabel = version == null ? null : StudyRules.VersionLabel(version.VersionNumber),
                    VersionStatus = version == null ? null : (int)version.Status,
                    VersionStatusName = version == null ? null : StudyRules.Name(version.Status),
                    // ملفات المخطط نفسه ثم ملفات نسخته المطبوعة — للعرض فقط (لا حذف من هذه الصفحة)
                    Files = files.Where(f => (f.OwnerType == (int)StudyEntityType.Drawing && f.OwnerId == d.Id)
                                             || (version != null && f.OwnerType == (int)StudyEntityType.Version && f.OwnerId == version.Id)).ToList()
                });
            }
            return rows;
        }
    }
}
