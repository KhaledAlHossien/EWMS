using Application.DTOs.Request.Reports;
using Application.DTOs.Response.Reports;
using MediatR;

namespace Application.Features.Reports.Queries.Export
{
    public record ExportReportQuery(string Key, ReportRunRequestDto Request) : IRequest<ReportFileDto>;
}
