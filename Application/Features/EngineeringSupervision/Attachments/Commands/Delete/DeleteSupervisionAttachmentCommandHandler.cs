using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Commands.Delete
{
    public class DeleteSupervisionAttachmentCommandHandler : IRequestHandler<DeleteSupervisionAttachmentCommand, Unit>
    {
        private readonly ISupervisionAttachmentService _service;
        private readonly SupervisionAttachmentSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionAttachmentCommandHandler(ISupervisionAttachmentService service, SupervisionAttachmentSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionAttachmentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var attachment = await _support.LoadAsync(request.Id);
            var owner = await _support.OwnerAsync(attachment, viewer);
            SupervisionAttachmentSupport.EnsureCanWrite(owner);
            await _support.EnsureKeepsScanAsync(owner, attachment);
            var name = attachment.FileName;
            await _service.DeleteAsync(attachment);   // الملف في المجلد يحذفه المنظّف الدوري
            await _support.LogAsync(owner, request.Id, SupervisionLogAction.Deleted, $"حذف المرفق «{name}» من {owner.Label}", viewer);
            return Unit.Value;
        }
    }
}
