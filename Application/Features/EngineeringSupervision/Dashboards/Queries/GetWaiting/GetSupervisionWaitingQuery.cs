using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Dashboards.Queries.GetWaiting
{
    public record GetSupervisionWaitingQuery(SupervisionWaitingFilterDto Filter) : IRequest<PagedResultDto<SupervisionWaitingDto>>;
}
