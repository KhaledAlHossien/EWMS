using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Queries.GetCommittees
{
    public record GetSupervisionTenderSessionCommitteesQuery(int TenderId) : IRequest<List<SupervisionDocumentPickDto>>;
}
