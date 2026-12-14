using Application.Common;
using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;

namespace Application.Features.CentralStudies.QualityReports
{
    /// <summary>ما تتشاركه عمليات تقرير ضبط الجودة: تقرير الجولة الحالية، ومن يرى ملفه</summary>
    public class StudyQualityReportSupport
    {
        private readonly IStudyProjectService _projects;
        private readonly StudyKit _kit;

        public StudyQualityReportSupport(IStudyProjectService projects, StudyKit kit)
        {
            _projects = projects;
            _kit = kit;
        }

        /// <summary>تقرير جولة الجودة الحالية (QualityReferredAt) أو null — متتبَّع</summary>
        public async Task<StudyQualityReport?> CurrentAsync(StudyProject project) =>
            project.QualityReferredAt is DateTime referredAt ? await _projects.GetQualityReportAsync(project.Id, referredAt) : null;

        public async Task<bool> HasCurrentAsync(StudyProject project) => await CurrentAsync(project) != null;

        public async Task<StudyQualityReportDto?> CurrentDtoAsync(StudyProject project) =>
            await CurrentAsync(project) is { } report ? ToDto(report, true) : null;

        /// <summary>تقارير الجولات كلها (الأحدث أولاً) مع علم الجولة الحالية</summary>
        public async Task<List<StudyQualityReportDto>> AllAsync(StudyProject project)
        {
            var reports = await _projects.GetQualityReportsAsync(project.Id);
            foreach (var r in reports) r.IsCurrent = r.ReferredAt == project.QualityReferredAt;
            return reports;
        }

        /// <summary>
        /// يرى التقارير صاحب الرؤية الكاملة للمشروع وقسم ضبط الجودة (ومدير النظام)، ومن يرى صفحة الطباعة والأرشفة
        /// (مكتب الطباعة والأرشفة ومن يرى المخططات) لأن التقرير يُطبع ويُؤرشف معها
        /// </summary>
        public async Task<bool> CanViewAsync(Viewer viewer, StudyProject project) =>
            StudyRules.InScope(viewer, project.BranchId)
            && (ProjectScope.For(viewer, project).IsFull || Archives.StudyArchiveRules.CanView(viewer, project.BranchId)
                || (await _kit.PlanAccessAsync(viewer, project)).Quality);

        public static StudyQualityReportDto ToDto(StudyQualityReport r, bool isCurrent) => new()
        {
            Id = r.Id,
            ReferredAt = r.ReferredAt,
            IsCurrent = isCurrent,
            FileName = r.FileName,
            ContentType = r.ContentType,
            Size = r.Size,
            UploadedByName = r.UploadedBy?.FullName ?? string.Empty,
            UploadedAt = r.UploadedAt
        };
    }
}
