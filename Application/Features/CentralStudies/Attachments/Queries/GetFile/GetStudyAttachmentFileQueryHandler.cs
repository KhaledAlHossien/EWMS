using Application.DTOs.Response.CentralStudies;
using Application.Features.MapLayers;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using MediatR;

namespace Application.Features.CentralStudies.Attachments.Queries.GetFile
{
    public class GetStudyAttachmentFileQueryHandler : IRequestHandler<GetStudyAttachmentFileQuery, StudyAttachmentContentDto>
    {
        private readonly IStudyAttachmentService _service;
        private readonly IFileStore _files;
        private readonly StudyKit _kit;

        public GetStudyAttachmentFileQueryHandler(IStudyAttachmentService service, IFileStore files, StudyKit kit)
        {
            _service = service;
            _files = files;
            _kit = kit;
        }

        public async Task<StudyAttachmentContentDto> Handle(GetStudyAttachmentFileQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var attachment = await _service.GetByIdAsync(request.Id) ?? throw new KeyNotFoundException("المرفق غير موجود");
            var owner = await _kit.ResolveOwnerAsync(StudyAttachmentSupport.OwnerTypeOf(attachment), StudyAttachmentSupport.OwnerIdOf(attachment));
            if (!StudyAttachmentSupport.CanView(viewer, owner) || !StudyAttachmentSupport.CanSeeAttachment(viewer, owner, attachment))
                throw new UnauthorizedAccessException("لا تملك صلاحية عرض هذا المرفق");
            var stream = _files.OpenRead(attachment.StorageKey);
            return new StudyAttachmentContentDto(attachment.FileName, attachment.ContentType, stream, MapFileRules.IsPreviewable(attachment.ContentType));
        }
    }
}
