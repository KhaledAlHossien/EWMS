using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Queries.GetAll
{
    public record GetSupervisionTendersQuery(SupervisionTenderFilterDto Filter) : IRequest<PagedResultDto<SupervisionTenderDto>>;
}
