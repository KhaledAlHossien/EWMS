using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Queries.GetAll
{
    public record GetSupervisionPriceMatchesQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionPriceMatchDto>>;
}
