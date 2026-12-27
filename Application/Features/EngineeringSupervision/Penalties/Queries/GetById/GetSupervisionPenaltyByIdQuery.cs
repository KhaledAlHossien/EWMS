using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Queries.GetById
{
    public record GetSupervisionPenaltyByIdQuery(int Id) : IRequest<SupervisionPenaltyDto>;
}
