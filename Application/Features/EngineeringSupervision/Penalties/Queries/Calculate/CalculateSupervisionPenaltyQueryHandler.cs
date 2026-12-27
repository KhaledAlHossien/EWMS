using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Queries.Calculate
{
    public class CalculateSupervisionPenaltyQueryHandler : IRequestHandler<CalculateSupervisionPenaltyQuery, SupervisionPenaltyCalculationDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public CalculateSupervisionPenaltyQueryHandler(SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _documents = documents;
            _kit = kit;
        }

        public async Task<SupervisionPenaltyCalculationDto> Handle(CalculateSupervisionPenaltyQuery request, CancellationToken ct)
        {
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.PenaltyLetter, request.ContractId, await _kit.ViewerAsync());
            var penalty = new SupervisionPenalty { JustifiedDays = request.JustifiedDays, StatementsTotal = request.StatementsTotal };
            SupervisionPenaltyRules.Calculate(penalty, contract, request.DelayTo);
            return SupervisionPenaltySupport.ToDto(penalty, contract.Currency);
        }
    }
}
