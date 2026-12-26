using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Delete
{
    public record DeleteSupervisionContractCommand(int Id) : IRequest<Unit>;
}
