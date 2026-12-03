using Application.DTOs.Response;
using Application.Interfaces;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Upload
{
    /// <summary>رفع ملف من مخطط التنفيذ الزمني أو استبداله: Kind 1 PDF، 2 XML (Primavera P6 أو MS Project) — يعيد تفاصيل المشروع</summary>
    public record UploadStudyScheduleFileCommand(int ProjectId, int Kind, IUploadReader Upload) : IRequest<StudyProjectDto>;
}
