using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Delete
{
    /// <summary>مسودة (أو مرفوضة) بلا مرفقات، ولا يذكرها تقرير مطابقة مواد أو كشوف</summary>
    public class DeleteSupervisionQuantityReportCommandHandler : IRequestHandler<DeleteSupervisionQuantityReportCommand, Unit>
    {
        private readonly ISupervisionQuantityService _quantities;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionQuantityReportCommandHandler(ISupervisionQuantityService quantities, SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _quantities = quantities;
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionQuantityReportCommand request, CancellationToken ct)
        {
            var document = await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentRules.QuantityKinds);
            await _quantities.GetWithLinesAsync(document.Id);   // سطوره تُحذف معه
            await _documents.DeleteAsync(document);
            return Unit.Value;
        }
    }
}
