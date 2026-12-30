using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Commands.Delete
{
    public record DeleteSupervisionContractChangeCommand(int Id) : IRequest<Unit>;
}
