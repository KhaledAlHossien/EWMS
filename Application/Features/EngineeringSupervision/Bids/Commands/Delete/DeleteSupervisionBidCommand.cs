using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Delete
{
    public record DeleteSupervisionBidCommand(int Id) : IRequest<Unit>;
}
