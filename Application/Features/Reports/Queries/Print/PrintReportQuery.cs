using Application.DTOs.Request.Reports;
using Application.DTOs.Response.Reports;
using MediatR;

namespace Application.Features.Reports.Queries.Print
{
    public record PrintReportQuery(string Key, ReportRunRequestDto Request) : IRequest<ReportPrintDto>;
}
