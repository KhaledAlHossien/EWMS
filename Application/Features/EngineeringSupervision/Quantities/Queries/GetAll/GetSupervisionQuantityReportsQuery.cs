using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetAll
{
    public record GetSupervisionQuantityReportsQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionQuantityReportDto>>;
}
