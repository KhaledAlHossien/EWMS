using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Queries.GetAll
{
    public record GetSupervisionInvestmentHandoversQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionInvestmentHandoverDto>>;
}
