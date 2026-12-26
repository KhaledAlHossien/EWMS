using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Commands.Delete
{
    public record DeleteSupervisionBoqCommand(int Id) : IRequest<Unit>;
}
