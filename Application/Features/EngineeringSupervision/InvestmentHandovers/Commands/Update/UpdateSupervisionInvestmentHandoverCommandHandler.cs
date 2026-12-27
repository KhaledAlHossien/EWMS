using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Update
{
    /// <summary>مسودة (أو مرفوض يعود مسودة)؛ وعقده لا يتغير</summary>
    public class UpdateSupervisionInvestmentHandoverCommandHandler : IRequestHandler<UpdateSupervisionInvestmentHandoverCommand, SupervisionInvestmentHandoverDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionInvestmentHandoverSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionInvestmentHandoverCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents,
            SupervisionInvestmentHandoverSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionInvestmentHandoverDto> Handle(UpdateSupervisionInvestmentHandoverCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.InvestmentHandover);
            var before = await _support.DetailAsync(document.Id, viewer);
            SupervisionInvestmentHandoverSupport.Apply(request.Dto, document);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            var changes = SupervisionInvestmentHandoverChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
