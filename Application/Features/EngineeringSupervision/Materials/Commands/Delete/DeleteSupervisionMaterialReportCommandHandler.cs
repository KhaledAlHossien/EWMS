using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Commands.Delete
{
    /// <summary>مسودة بلا مرفقات</summary>
    public class DeleteSupervisionMaterialReportCommandHandler : IRequestHandler<DeleteSupervisionMaterialReportCommand, Unit>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionMaterialService _materials;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionMaterialReportCommandHandler(ISupervisionDocumentService service, ISupervisionMaterialService materials,
            SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _service = service;
            _materials = materials;
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionMaterialReportCommand request, CancellationToken ct)
        {
            var document = await _documents.LoadDraftAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentKind.MaterialReport);
            await _documents.EnsureNoAttachmentsAsync(document);
            await _materials.GetWithLinesAsync(document.Id);   // مواده تُحذف معه
            await _service.DeleteAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Deleted, "حذف");
            return Unit.Value;
        }
    }
}
