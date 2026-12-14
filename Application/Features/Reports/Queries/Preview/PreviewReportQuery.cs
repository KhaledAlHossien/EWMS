using Application.DTOs.Request.Reports;
using Application.DTOs.Response.Reports;
using MediatR;

namespace Application.Features.Reports.Queries.Preview
{
    /// <summary>أول الصفوف مع العدد الكلي — لا تُسجَّل</summary>
    public record PreviewReportQuery(string Key, ReportRunRequestDto Request) : IRequest<ReportPreviewDto>;
}
