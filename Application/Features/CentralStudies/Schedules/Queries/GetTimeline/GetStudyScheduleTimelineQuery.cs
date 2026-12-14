using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Queries.GetTimeline
{
    /// <summary>مخطط التنفيذ الزمني مقروءاً من ملف XML للعرض التفاعلي</summary>
    public record GetStudyScheduleTimelineQuery(int ProjectId) : IRequest<StudyScheduleTimelineDto>;
}
