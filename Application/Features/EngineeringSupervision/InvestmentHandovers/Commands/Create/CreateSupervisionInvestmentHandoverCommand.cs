using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Create
{
    public record CreateSupervisionInvestmentHandoverCommand(SupervisionInvestmentHandoverFormDto Dto) : IRequest<SupervisionInvestmentHandoverDto>;
}
