using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Delete
{
    public record DeleteSupervisionQuantityReportCommand(int Id) : IRequest<Unit>;
}
