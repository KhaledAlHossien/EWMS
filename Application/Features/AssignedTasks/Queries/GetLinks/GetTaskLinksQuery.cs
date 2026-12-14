using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Queries.GetLinks
{
    public record GetTaskLinksQuery(int TaskId) : IRequest<List<TaskLinkDto>>;
}
