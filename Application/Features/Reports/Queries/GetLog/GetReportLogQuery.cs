using Application.DTOs.Request.Reports;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.Reports;
using MediatR;

namespace Application.Features.Reports.Queries.GetLog
{
    public record GetReportLogQuery(ReportLogFilterDto Filter) : IRequest<PagedResultDto<ReportLogDto>>;
}
