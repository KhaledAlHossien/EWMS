using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Delete
{
    /// <summary>مسودة بلا مرفقات ولا يذكرها تقرير مطابقة مواد</summary>
    public class DeleteSupervisionQuantityReportCommandHandler : IRequestHandler<DeleteSupervisionQuantityReportCommand, Unit>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionQuantityService _quantities;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionQuantityReportCommandHandler(ISupervisionDocumentService service, ISupervisionQuantityService quantities,
            SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _service = service;
            _quantities = quantities;
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionQuantityReportCommand request, CancellationToken ct)
        {
            var document = await _documents.LoadDraftAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentKind.QuantityReport);
            await _documents.EnsureNoAttachmentsAsync(document);
            if (await _quantities.GetMaterialReportsAsync(document.Id) is { Count: > 0 } reports)
                throw new InvalidOperationException($"تذكره تقارير مطابقة المواد: {string.Join("، ", reports.Order())} — غيّرها أولاً");
            await _quantities.GetWithLinesAsync(document.Id);   // سطوره تُحذف معه
            await _service.DeleteAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Deleted, "حذف");
            return Unit.Value;
        }
    }
}
