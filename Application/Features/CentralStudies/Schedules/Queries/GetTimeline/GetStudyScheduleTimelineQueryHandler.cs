using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Queries.GetTimeline
{
    /// <summary>يُقرأ الملف من المجلد عند كل طلب (تدفقاً، بلا تحميله كاملاً)؛ لمن يرى المخطط (StudyScheduleRules.CanView)</summary>
    public class GetStudyScheduleTimelineQueryHandler : IRequestHandler<GetStudyScheduleTimelineQuery, StudyScheduleTimelineDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IFileStore _files;
        private readonly StudyKit _kit;
        private readonly StudyScheduleSupport _support;

        public GetStudyScheduleTimelineQueryHandler(IStudyProjectService service, IFileStore files, StudyKit kit, StudyScheduleSupport support)
        {
            _service = service;
            _files = files;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyScheduleTimelineDto> Handle(GetStudyScheduleTimelineQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadForViewAsync(request.ProjectId, viewer);
            var file = await _service.GetScheduleFileAsync(project.Id, StudyScheduleFileKind.Xml)
                ?? throw new KeyNotFoundException("لم يُرفع ملف XML للجدول الزمني لتنفيذ المشروع بعد");
            await using var content = _files.OpenRead(file.StorageKey);
            return ScheduleXml.Parse(content);
        }
    }
}
