using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.QualityReports.Queries.GetAll
{
    public record GetSupervisionQualityReportsQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionQualityReportDto>>;
}
