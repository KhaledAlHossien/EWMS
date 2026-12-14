using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using MediatR;

namespace Application.Features.CentralStudies.QualityReports.Queries.GetFile
{
    /// <summary>لصاحب الرؤية الكاملة للمشروع ولقسم ضبط الجودة ولمن يرى صفحة الطباعة والأرشفة (فرع المشروع أولاً)، وإلا 403</summary>
    public class GetStudyQualityReportFileQueryHandler : IRequestHandler<GetStudyQualityReportFileQuery, StudyAttachmentContentDto>
    {
        private readonly IStudyProjectService _projects;
        private readonly IFileStore _files;
        private readonly StudyKit _kit;
        private readonly StudyQualityReportSupport _support;

        public GetStudyQualityReportFileQueryHandler(IStudyProjectService projects, IFileStore files, StudyKit kit, StudyQualityReportSupport support)
        {
            _projects = projects;
            _files = files;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyAttachmentContentDto> Handle(GetStudyQualityReportFileQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var report = await _projects.GetQualityReportByIdAsync(request.ReportId) ?? throw new KeyNotFoundException("التقرير غير موجود");
            var project = await _projects.GetByIdAsync(report.ProjectId) ?? throw new KeyNotFoundException("المشروع غير موجود");
            StudyRules.EnsureInScope(viewer, project.BranchId);
            if (!await _support.CanViewAsync(viewer, project))
                throw new UnauthorizedAccessException("يرى تقرير ضبط الجودة صاحب الرؤية الكاملة للمشروع وقسم ضبط الجودة ومكتب الطباعة والأرشفة");
            return new StudyAttachmentContentDto(report.FileName, report.ContentType, _files.OpenRead(report.StorageKey), true);
        }
    }
}
