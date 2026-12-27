using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Commands.Delete
{
    /// <summary>مسودة (أو مرفوضة) بلا مرفقات</summary>
    public class DeleteSupervisionMaterialReportCommandHandler : IRequestHandler<DeleteSupervisionMaterialReportCommand, Unit>
    {
        private readonly ISupervisionMaterialService _materials;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionMaterialReportCommandHandler(ISupervisionMaterialService materials, SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _materials = materials;
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionMaterialReportCommand request, CancellationToken ct)
        {
            var document = await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentRules.MaterialKinds);
            await _materials.GetWithLinesAsync(document.Id);   // مواده تُحذف معه
            await _documents.DeleteAsync(document);
            return Unit.Value;
        }
    }
}
