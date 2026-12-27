using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Delete
{
    public record DeleteSupervisionVisitCommand(int Id) : IRequest<Unit>;
}
