using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Findings.Queries.GetById
{
    public record GetSupervisionFindingByIdQuery(int Id) : IRequest<SupervisionFindingDto>;
}
