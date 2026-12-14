using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Commands.DeleteChecklistItem
{
    public record DeleteChecklistItemCommand(int ItemId) : IRequest<AssignedTaskDetailDto>;
}
