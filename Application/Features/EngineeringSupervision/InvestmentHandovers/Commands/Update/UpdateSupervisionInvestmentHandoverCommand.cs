using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Update
{
    public record UpdateSupervisionInvestmentHandoverCommand(int Id, SupervisionInvestmentHandoverFormDto Dto) : IRequest<SupervisionInvestmentHandoverDto>;
}
