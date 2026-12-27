using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Commands.Delete
{
    public record DeleteSupervisionAcceptanceCommand(int Id) : IRequest<Unit>;
}
