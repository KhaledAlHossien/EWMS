using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.QualityReports.Queries.GetFile
{
    /// <summary>ملف تقرير ضبط الجودة (PDF يُعرض داخل الصفحة)</summary>
    public record GetStudyQualityReportFileQuery(int ReportId) : IRequest<StudyAttachmentContentDto>;
}
