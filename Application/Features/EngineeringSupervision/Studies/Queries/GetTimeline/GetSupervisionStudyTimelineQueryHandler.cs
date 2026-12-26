using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Schedules;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetTimeline
{
    /// <summary>الجدول الزمني لتنفيذ المشروع تفاعلياً، مقروءاً من ملف XML نفسه (المحلل نفسه المستعمل في فرع الدراسات)</summary>
    public class GetSupervisionStudyTimelineQueryHandler : IRequestHandler<GetSupervisionStudyTimelineQuery, StudyScheduleTimelineDto>
    {
        private readonly IStudyProjectService _studyProjects;
        private readonly IFileStore _files;
        private readonly SupervisionStudySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionStudyTimelineQueryHandler(IStudyProjectService studyProjects, IFileStore files, SupervisionStudySupport support, SupervisionKit kit)
        {
            _studyProjects = studyProjects;
            _files = files;
            _support = support;
            _kit = kit;
        }

        public async Task<StudyScheduleTimelineDto> Handle(GetSupervisionStudyTimelineQuery request, CancellationToken ct)
        {
            var (studyId, _) = await _support.StudyOfAsync(request.ProjectId, await _kit.ViewerAsync());
            var file = await _studyProjects.GetScheduleFileAsync(studyId, StudyScheduleFileKind.Xml)
                ?? throw new KeyNotFoundException("لا ملف XML للجدول الزمني لتنفيذ المشروع في هذه الدراسة");
            await using var content = _files.OpenRead(file.StorageKey);
            return ScheduleXml.Parse(content);
        }
    }
}
