using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Commands.DeleteAttachment
{
    public record DeleteTaskAttachmentCommand(int AttachmentId) : IRequest<AssignedTaskDetailDto>;
}
