using MediatR;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Delete
{
    public record DeleteSupervisionExecutingBranchCommand(int Id) : IRequest<Unit>;
}
