using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Queries.GetTimeline
{
    /// <summary>الجدول الزمني لتنفيذ المشروع مقروءاً من ملف XML للعرض التفاعلي</summary>
    public record GetStudyScheduleTimelineQuery(int ProjectId) : IRequest<StudyScheduleTimelineDto>;
}
