using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Queries.GetAll
{
    public record GetSupervisionMaterialReportsQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionMaterialReportDto>>;
}
