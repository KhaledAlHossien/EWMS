using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Queries.GetById
{
    public record GetSupervisionInvestmentHandoverByIdQuery(int Id) : IRequest<SupervisionInvestmentHandoverDto>;
}
