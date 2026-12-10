using Application.DTOs.Response;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Approve
{
    /// <summary>موافقة إدارة التصميم على مخطط التنفيذ الزمني المؤكَّد (الخطوة 4): بعدها الطباعة والأرشفة</summary>
    public record ApproveStudyScheduleCommand(int ProjectId) : IRequest<StudyProjectDto>;
}
