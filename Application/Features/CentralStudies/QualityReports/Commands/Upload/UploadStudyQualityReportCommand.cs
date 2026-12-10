using Application.DTOs.Response;
using Application.Interfaces;
using MediatR;

namespace Application.Features.CentralStudies.QualityReports.Commands.Upload
{
    /// <summary>رفع تقرير ضبط الجودة (PDF) على مهمته الإلزامية أو استبداله — يكمل المهمة ويعيدها بعد الرفع</summary>
    public record UploadStudyQualityReportCommand(int TaskId, IUploadReader Upload) : IRequest<StageTaskDto>;
}
