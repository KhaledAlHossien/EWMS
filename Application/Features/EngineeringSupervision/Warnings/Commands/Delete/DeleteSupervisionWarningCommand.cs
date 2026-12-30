using MediatR;

namespace Application.Features.EngineeringSupervision.Warnings.Commands.Delete
{
    public record DeleteSupervisionWarningCommand(int Id) : IRequest<Unit>;
}
