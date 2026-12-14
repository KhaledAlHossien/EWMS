using Application.DTOs.Request.AssignedTasks;
using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Commands.AddLink
{
    public record AddTaskLinkCommand(int TaskId, AddTaskLinkRequestDto Dto) : IRequest<List<TaskLinkDto>>;
}
