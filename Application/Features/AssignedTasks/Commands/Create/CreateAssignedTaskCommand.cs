using Application.DTOs.Request.AssignedTasks;
using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Commands.Create
{
    public record CreateAssignedTaskCommand(CreateAssignedTaskRequestDto Dto) : IRequest<AssignedTaskDetailDto>;
}
