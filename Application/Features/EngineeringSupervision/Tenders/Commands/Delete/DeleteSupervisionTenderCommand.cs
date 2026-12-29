using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Delete
{
    public record DeleteSupervisionTenderCommand(int Id) : IRequest<Unit>;
}
