using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Update
{
    /// <summary>مسودة فقط؛ وعقدها لا يتغير</summary>
    public class UpdateSupervisionQuantityReportCommandHandler : IRequestHandler<UpdateSupervisionQuantityReportCommand, SupervisionQuantityReportDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionQuantityService _quantities;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionQuantitySupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionQuantityReportCommandHandler(ISupervisionDocumentService service, ISupervisionQuantityService quantities,
            SupervisionDocumentSupport documents, SupervisionQuantitySupport support, SupervisionKit kit)
        {
            _service = service;
            _quantities = quantities;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionQuantityReportDto> Handle(UpdateSupervisionQuantityReportCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadDraftAsync(request.Id, viewer, SupervisionDocumentKind.QuantityReport);
            var before = await _support.DetailAsync(document.Id, viewer);
            await _quantities.GetWithLinesAsync(document.Id);
            await _support.ApplyAsync(request.Dto, document);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            var changes = SupervisionQuantityChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
