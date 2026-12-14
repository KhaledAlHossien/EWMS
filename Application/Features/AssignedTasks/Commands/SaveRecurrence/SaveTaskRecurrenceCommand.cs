using Application.DTOs.Request.AssignedTasks;
using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Commands.SaveRecurrence
{
    public record SaveTaskRecurrenceCommand(int? Id, SaveTaskRecurrenceRequestDto Dto) : IRequest<TaskRecurrenceDto>;
}
