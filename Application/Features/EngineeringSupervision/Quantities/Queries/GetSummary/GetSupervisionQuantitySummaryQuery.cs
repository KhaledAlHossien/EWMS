using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetSummary
{
    public record GetSupervisionQuantitySummaryQuery(int ContractId) : IRequest<SupervisionQuantitySummaryDto>;
}
