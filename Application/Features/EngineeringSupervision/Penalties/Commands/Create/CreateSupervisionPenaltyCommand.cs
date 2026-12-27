using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Commands.Create
{
    public record CreateSupervisionPenaltyCommand(SupervisionPenaltyFormDto Dto) : IRequest<SupervisionPenaltyDto>;
}
