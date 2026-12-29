using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Commands.Delete
{
    public record DeleteSupervisionTenderSessionCommand(int Id) : IRequest<Unit>;
}
