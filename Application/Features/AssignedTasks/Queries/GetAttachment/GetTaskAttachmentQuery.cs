using Application.DTOs.Response.AssignedTasks;
using MediatR;

namespace Application.Features.AssignedTasks.Queries.GetAttachment
{
    public record GetTaskAttachmentQuery(int AttachmentId) : IRequest<TaskAttachmentFileDto>;
}
