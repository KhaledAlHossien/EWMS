using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Queries.GetOptions
{
    public class GetSupervisionContractorOptionsQueryHandler : IRequestHandler<GetSupervisionContractorOptionsQuery, List<SupervisionContractorBriefDto>>
    {
        private const int Limit = 50;
        private readonly ISupervisionContractorService _service;

        public GetSupervisionContractorOptionsQueryHandler(ISupervisionContractorService service) => _service = service;

        public async Task<List<SupervisionContractorBriefDto>> Handle(GetSupervisionContractorOptionsQuery request, CancellationToken ct)
        {
            var today = DateTime.Today;
            var rows = await _service.GetBriefAsync(request.Search, Limit);
            foreach (var row in rows)
            {
                var status = (SupervisionContractorStatus)row.Status;
                row.KindName = SupervisionRules.Name((SupervisionContractorKind)row.Kind);
                row.StatusName = SupervisionRules.Name(status);
                row.IsEligible = SupervisionRules.IsEligible(status, row.StatusUntil, today);
                row.Warnings = SupervisionRules.ContractorWarnings(row.RegisterExpiry, row.UnionExpiry, today);
            }
            return rows;
        }
    }
}
