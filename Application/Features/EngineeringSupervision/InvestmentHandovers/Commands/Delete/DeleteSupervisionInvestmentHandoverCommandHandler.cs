using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Delete
{
    public class DeleteSupervisionInvestmentHandoverCommandHandler : IRequestHandler<DeleteSupervisionInvestmentHandoverCommand, Unit>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionInvestmentHandoverCommandHandler(SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionInvestmentHandoverCommand request, CancellationToken ct)
        {
            await _documents.DeleteAsync(await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentKind.InvestmentHandover));
            return Unit.Value;
        }
    }
}
