using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Queries.GetAll
{
    public record GetSupervisionVisitsQuery(SupervisionVisitFilterDto Filter) : IRequest<PagedResultDto<SupervisionVisitDto>>;
}
