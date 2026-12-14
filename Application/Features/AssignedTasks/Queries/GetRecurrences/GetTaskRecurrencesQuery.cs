using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Queries.GetRecurrences
{
    public record GetTaskRecurrencesQuery : IRequest<List<TaskRecurrenceDto>>;
}
