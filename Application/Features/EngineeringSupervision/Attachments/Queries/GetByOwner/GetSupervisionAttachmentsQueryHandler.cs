using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Queries.GetByOwner
{
    public class GetSupervisionAttachmentsQueryHandler : IRequestHandler<GetSupervisionAttachmentsQuery, List<SupervisionAttachmentDto>>
    {
        private readonly ISupervisionAttachmentService _service;
        private readonly SupervisionAttachmentSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionAttachmentsQueryHandler(ISupervisionAttachmentService service, SupervisionAttachmentSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<List<SupervisionAttachmentDto>> Handle(GetSupervisionAttachmentsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var owner = await _support.OwnerAsync((SupervisionEntityType)request.OwnerType, request.OwnerId, viewer);
            SupervisionAttachmentSupport.EnsureCanView(owner, viewer);
            var files = await _service.GetForOwnerAsync(owner.Type, owner.Id);
            var canWrite = SupervisionAttachmentSupport.CanWrite(owner, viewer);
            foreach (var file in files) file.CanEdit = file.CanDelete = canWrite;
            return files;
        }
    }
}
