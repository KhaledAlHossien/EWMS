using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Queries.GetFile
{
    public class GetStudyScheduleFileQueryHandler : IRequestHandler<GetStudyScheduleFileQuery, StudyAttachmentContentDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IFileStore _files;
        private readonly StudyKit _kit;
        private readonly StudyScheduleSupport _support;

        public GetStudyScheduleFileQueryHandler(IStudyProjectService service, IFileStore files, StudyKit kit, StudyScheduleSupport support)
        {
            _service = service;
            _files = files;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyAttachmentContentDto> Handle(GetStudyScheduleFileQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var kind = StudyScheduleSupport.KindOf(request.Kind);
            var project = await _support.LoadForViewAsync(request.ProjectId, viewer);
            var file = await _service.GetScheduleFileAsync(project.Id, kind)
                ?? throw new KeyNotFoundException($"لم يُرفع {StudyRules.Name(kind)} للجدول الزمني لتنفيذ المشروع بعد");
            return new StudyAttachmentContentDto(file.FileName, file.ContentType, _files.OpenRead(file.StorageKey),
                kind == StudyScheduleFileKind.Pdf);
        }
    }
}
