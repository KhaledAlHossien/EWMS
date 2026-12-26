using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetQualityReportFile
{
    /// <summary>تقرير ضبط الجودة المعتمد (جولة الاعتماد الأخيرة)</summary>
    public record GetSupervisionStudyQualityReportFileQuery(int ProjectId) : IRequest<SupervisionFileDto>;
}
