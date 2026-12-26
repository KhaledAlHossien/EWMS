using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Schedules;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetScheduleFile
{
    public class GetSupervisionStudyScheduleFileQueryHandler : IRequestHandler<GetSupervisionStudyScheduleFileQuery, SupervisionFileDto>
    {
        private readonly IStudyProjectService _studyProjects;
        private readonly IFileStore _files;
        private readonly SupervisionStudySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionStudyScheduleFileQueryHandler(IStudyProjectService studyProjects, IFileStore files, SupervisionStudySupport support, SupervisionKit kit)
        {
            _studyProjects = studyProjects;
            _files = files;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionFileDto> Handle(GetSupervisionStudyScheduleFileQuery request, CancellationToken ct)
        {
            var kind = StudyScheduleSupport.KindOf(request.Kind);
            var (studyId, _) = await _support.StudyOfAsync(request.ProjectId, await _kit.ViewerAsync());
            var file = await _studyProjects.GetScheduleFileAsync(studyId, kind)
                ?? throw new KeyNotFoundException($"لا {StudyRules.Name(kind)} للجدول الزمني لتنفيذ المشروع في هذه الدراسة");
            return new SupervisionFileDto(file.FileName, file.ContentType, _files.OpenRead(file.StorageKey), kind == StudyScheduleFileKind.Pdf);
        }
    }
}
