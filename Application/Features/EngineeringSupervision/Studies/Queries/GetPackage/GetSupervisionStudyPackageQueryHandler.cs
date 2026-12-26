using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.CentralStudies.QualityReports;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetPackage
{
    public class GetSupervisionStudyPackageQueryHandler : IRequestHandler<GetSupervisionStudyPackageQuery, SupervisionStudyPackageDto>
    {
        private readonly ISupervisionStudyService _studies;
        private readonly IStudyProjectService _studyProjects;
        private readonly SupervisionStudySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionStudyPackageQueryHandler(ISupervisionStudyService studies, IStudyProjectService studyProjects,
            SupervisionStudySupport support, SupervisionKit kit)
        {
            _studies = studies;
            _studyProjects = studyProjects;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionStudyPackageDto> Handle(GetSupervisionStudyPackageQuery request, CancellationToken ct)
        {
            var (studyId, openedVersion) = await _support.StudyOfAsync(request.ProjectId, await _kit.ViewerAsync());
            var (package, qualityReferredAt) = await _studies.GetPackageHeaderAsync(studyId) ?? throw new KeyNotFoundException("مشروع الدراسة غير موجود");
            package.OpenedVersion = openedVersion;
            package.Drawings = await _support.DrawingsAsync(studyId);
            package.ScheduleFiles = await _studyProjects.GetScheduleFilesAsync(studyId);
            package.HasTimeline = package.ScheduleFiles.Any(f => f.Kind == (int)StudyScheduleFileKind.Xml);
            if (qualityReferredAt is DateTime referredAt && await _studyProjects.GetQualityReportAsync(studyId, referredAt) is { } report)
                package.QualityReport = StudyQualityReportSupport.ToDto(report, true);
            return package;
        }
    }
}
