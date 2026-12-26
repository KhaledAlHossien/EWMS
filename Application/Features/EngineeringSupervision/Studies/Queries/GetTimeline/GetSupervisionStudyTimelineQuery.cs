using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetTimeline
{
    public record GetSupervisionStudyTimelineQuery(int ProjectId) : IRequest<StudyScheduleTimelineDto>;
}
