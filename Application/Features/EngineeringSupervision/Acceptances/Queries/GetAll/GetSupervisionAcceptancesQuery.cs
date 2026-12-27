using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Queries.GetAll
{
    public record GetSupervisionAcceptancesQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionAcceptanceDto>>;
}
