using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderAwards.Queries.GetAll
{
    public record GetSupervisionTenderAwardsQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionTenderAwardDto>>;
}
