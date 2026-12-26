using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Commands.Delete
{
    public record DeleteSupervisionProjectCommand(int Id) : IRequest<Unit>;
}
