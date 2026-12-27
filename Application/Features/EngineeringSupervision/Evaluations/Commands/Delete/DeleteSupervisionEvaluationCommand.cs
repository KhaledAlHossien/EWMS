using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Commands.Delete
{
    public record DeleteSupervisionEvaluationCommand(int Id) : IRequest<Unit>;
}
