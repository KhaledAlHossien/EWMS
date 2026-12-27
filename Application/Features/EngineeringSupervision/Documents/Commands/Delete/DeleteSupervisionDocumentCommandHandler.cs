using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Delete
{
    /// <summary>مسودة بلا مرفقات؛ والمؤرشفة تُعاد إلى مسودة أولاً</summary>
    public class DeleteSupervisionDocumentCommandHandler : IRequestHandler<DeleteSupervisionDocumentCommand, Unit>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionDocumentCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionDocumentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _support.LoadDraftAsync(request.Id, viewer);
            SupervisionGeneralDocumentSupport.EnsureGeneral(document);
            await _support.EnsureNoAttachmentsAsync(document);
            await _service.DeleteAsync(document);
            await _support.LogAsync(document, SupervisionLogAction.Deleted, "حذف");
            return Unit.Value;
        }
    }
}
