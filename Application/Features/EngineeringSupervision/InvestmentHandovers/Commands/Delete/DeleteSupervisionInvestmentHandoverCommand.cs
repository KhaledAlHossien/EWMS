using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Delete
{
    public record DeleteSupervisionInvestmentHandoverCommand(int Id) : IRequest<Unit>;
}
