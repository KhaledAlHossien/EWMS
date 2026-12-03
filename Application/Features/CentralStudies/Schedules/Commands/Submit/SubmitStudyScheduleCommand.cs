using Application.DTOs.Response;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Submit
{
    /// <summary>تأكيد رفع مخطط التنفيذ الزمني (بعد رفع الملفين): ينتقل المشروع إلى الخطوة 4 فيُطلب الإنجاز</summary>
    public record SubmitStudyScheduleCommand(int ProjectId) : IRequest<StudyProjectDto>;
}
