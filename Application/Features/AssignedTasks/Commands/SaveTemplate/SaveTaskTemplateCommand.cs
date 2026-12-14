using Application.DTOs.Request.AssignedTasks;
using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Commands.SaveTemplate
{
    public record SaveTaskTemplateCommand(int? Id, SaveTaskTemplateRequestDto Dto) : IRequest<TaskTemplateDto>;
}
