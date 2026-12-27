using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Commands.Delete
{
    public record DeleteSupervisionPenaltyCommand(int Id) : IRequest<Unit>;
}
