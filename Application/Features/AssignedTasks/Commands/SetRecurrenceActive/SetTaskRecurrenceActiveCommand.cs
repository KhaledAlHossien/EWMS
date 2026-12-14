using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Commands.SetRecurrenceActive
{
    public record SetTaskRecurrenceActiveCommand(int Id, bool IsActive) : IRequest<TaskRecurrenceDto>;
}
