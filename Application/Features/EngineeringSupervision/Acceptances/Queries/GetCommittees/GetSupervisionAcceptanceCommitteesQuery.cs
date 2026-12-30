using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Queries.GetCommittees
{
    /// <param name="Kind">نوع المحضر: 45 أو 48</param>
    public record GetSupervisionAcceptanceCommitteesQuery(int ContractId, int Kind) : IRequest<List<SupervisionDocumentPickDto>>;
}
