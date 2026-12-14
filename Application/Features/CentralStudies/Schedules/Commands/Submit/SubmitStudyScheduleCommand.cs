using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Submit
{
    /// <summary>تأكيد رفع مخطط التنفيذ الزمني (بعد رفع ملف PDF؛ XML اختياري): ينتقل المشروع إلى الخطوة 4 وتبدأ تواقيع اعتماده</summary>
    public record SubmitStudyScheduleCommand(int ProjectId) : IRequest<StudyProjectDto>;
}
