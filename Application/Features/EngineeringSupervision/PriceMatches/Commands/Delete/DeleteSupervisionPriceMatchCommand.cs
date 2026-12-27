using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Commands.Delete
{
    public record DeleteSupervisionPriceMatchCommand(int Id) : IRequest<Unit>;
}
