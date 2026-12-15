using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.Common;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Upload
{
    /// <summary>رفع ملف من الجدول الزمني لتنفيذ المشروع أو استبداله: Kind 1 PDF، 2 XML (Primavera P6 أو MS Project) — يعيد تفاصيل المشروع</summary>
    public record UploadStudyScheduleFileCommand(int ProjectId, int Kind, IUploadReader Upload) : IRequest<StudyProjectDto>;
}
