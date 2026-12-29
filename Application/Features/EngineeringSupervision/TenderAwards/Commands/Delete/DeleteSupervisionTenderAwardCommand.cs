using MediatR;

namespace Application.Features.EngineeringSupervision.TenderAwards.Commands.Delete
{
    public record DeleteSupervisionTenderAwardCommand(int Id) : IRequest<Unit>;
}
