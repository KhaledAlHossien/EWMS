using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.Common;
using MediatR;

namespace Application.Features.CentralStudies.QualityReports.Commands.Upload
{
    /// <summary>رفع تقرير ضبط الجودة (PDF) على مهمته الإلزامية أو استبداله — يكمل المهمة ويعيدها بعد الرفع</summary>
    public record UploadStudyQualityReportCommand(int TaskId, IUploadReader Upload) : IRequest<StageTaskDto>;
}
