using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Commands.Delete
{
    public record DeleteSupervisionAttachmentCommand(int Id) : IRequest<Unit>;
}
