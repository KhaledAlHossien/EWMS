using Application.DTOs.Response;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Submit
{
    /// <summary>تأكيد رفع مخطط التنفيذ الزمني (بعد رفع ملف PDF؛ XML اختياري): ينتقل المشروع إلى الخطوة 4 بانتظار موافقة إدارة التصميم</summary>
    public record SubmitStudyScheduleCommand(int ProjectId) : IRequest<StudyProjectDto>;
}
