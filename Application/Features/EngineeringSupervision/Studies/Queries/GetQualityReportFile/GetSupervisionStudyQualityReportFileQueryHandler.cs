using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetQualityReportFile
{
    public class GetSupervisionStudyQualityReportFileQueryHandler : IRequestHandler<GetSupervisionStudyQualityReportFileQuery, SupervisionFileDto>
    {
        private readonly ISupervisionStudyService _studies;
        private readonly IStudyProjectService _studyProjects;
        private readonly IFileStore _files;
        private readonly SupervisionStudySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionStudyQualityReportFileQueryHandler(ISupervisionStudyService studies, IStudyProjectService studyProjects, IFileStore files,
            SupervisionStudySupport support, SupervisionKit kit)
        {
            _studies = studies;
            _studyProjects = studyProjects;
            _files = files;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionFileDto> Handle(GetSupervisionStudyQualityReportFileQuery request, CancellationToken ct)
        {
            var (studyId, _) = await _support.StudyOfAsync(request.ProjectId, await _kit.ViewerAsync());
            var header = await _studies.GetPackageHeaderAsync(studyId);
            var report = header?.QualityReferredAt is DateTime referredAt ? await _studyProjects.GetQualityReportAsync(studyId, referredAt) : null;
            if (report == null) throw new KeyNotFoundException("لا تقرير ضبط جودة لهذه الدراسة");
            return new SupervisionFileDto(report.FileName, report.ContentType, _files.OpenRead(report.StorageKey), true);
        }
    }
}
