using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.MapLayers;
using Application.Interfaces.Common;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Queries.GetFile
{
    public class GetSupervisionAttachmentFileQueryHandler : IRequestHandler<GetSupervisionAttachmentFileQuery, SupervisionFileDto>
    {
        private readonly IFileStore _files;
        private readonly SupervisionAttachmentSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionAttachmentFileQueryHandler(IFileStore files, SupervisionAttachmentSupport support, SupervisionKit kit)
        {
            _files = files;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionFileDto> Handle(GetSupervisionAttachmentFileQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var attachment = await _support.LoadAsync(request.Id);
            SupervisionAttachmentSupport.EnsureCanView(await _support.OwnerAsync(attachment, viewer), viewer);
            return new SupervisionFileDto(attachment.FileName, attachment.ContentType, _files.OpenRead(attachment.StorageKey),
                MapFileRules.IsPreviewable(attachment.ContentType));
        }
    }
}
