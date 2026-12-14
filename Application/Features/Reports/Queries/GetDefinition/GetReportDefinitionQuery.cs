using Application.DTOs.Response.Reports;
using MediatR;

namespace Application.Features.Reports.Queries.GetDefinition
{
    public record GetReportDefinitionQuery(string Key) : IRequest<ReportDefinitionDto>;
}
