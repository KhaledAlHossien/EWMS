using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Commands.Update
{
    public record UpdateSupervisionPenaltyCommand(int Id, SupervisionPenaltyFormDto Dto) : IRequest<SupervisionPenaltyDto>;
}
