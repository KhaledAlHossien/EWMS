using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Queries.GetCommittees
{
    /// <summary>قرارات لجنة هذا المحضر في العقد، وأولها ما يُبنى عليه إن لم يُختر غيره</summary>
    public class GetSupervisionAcceptanceCommitteesQueryHandler : IRequestHandler<GetSupervisionAcceptanceCommitteesQuery, List<SupervisionDocumentPickDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionKit _kit;

        public GetSupervisionAcceptanceCommitteesQueryHandler(ISupervisionDocumentService service, SupervisionContractSupport contracts, SupervisionKit kit)
        {
            _service = service;
            _contracts = contracts;
            _kit = kit;
        }

        public async Task<List<SupervisionDocumentPickDto>> Handle(GetSupervisionAcceptanceCommitteesQuery request, CancellationToken ct)
        {
            var contract = await _contracts.LoadAsync(request.ContractId, await _kit.ViewerAsync());
            var committee = SupervisionAcceptanceRules.CommitteeOf((SupervisionDocumentKind)request.Kind);
            var items = await _service.GetCommitteesAsync(committee, contract.Project.BranchId, contract.Id);
            if (items.Count > 0) items[0].IsDefault = true;
            return items;
        }
    }
}
