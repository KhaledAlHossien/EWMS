using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Delete
{
    public record DeleteSupervisionContractAnnexCommand(int Id) : IRequest<Unit>;
}
