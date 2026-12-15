using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Approve
{
    /// <summary>موافقة المستخدم بسطره الحالي في تواقيع الجدول الزمني لتنفيذ المشروع (الخطوة 4)؛ اكتمالها = الطباعة والأرشفة</summary>
    public record ApproveStudyScheduleCommand(int ProjectId) : IRequest<StudyProjectDto>;
}
