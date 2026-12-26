using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Delete
{
    public record DeleteSupervisionGuaranteeCommand(int Id) : IRequest<Unit>;
}
