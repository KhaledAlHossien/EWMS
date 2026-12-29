using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Queries.GetAll
{
    public record GetSupervisionTenderSessionsQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionTenderSessionDto>>;
}
