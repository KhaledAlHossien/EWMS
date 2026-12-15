using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Return
{
    /// <summary>إعادة إدارة التصميم الجدول الزمني لتنفيذ المشروع إلى التخطيط بسبب: يعود المشروع إلى الخطوة 3 فيُستبدل المخطط ويُؤكَّد من جديد</summary>
    public record ReturnStudyScheduleCommand(int ProjectId, string Reason) : IRequest<StudyProjectDto>;
}
