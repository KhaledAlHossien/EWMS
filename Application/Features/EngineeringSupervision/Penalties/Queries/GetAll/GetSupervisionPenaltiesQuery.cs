using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Queries.GetAll
{
    public record GetSupervisionPenaltiesQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionPenaltyDto>>;
}
