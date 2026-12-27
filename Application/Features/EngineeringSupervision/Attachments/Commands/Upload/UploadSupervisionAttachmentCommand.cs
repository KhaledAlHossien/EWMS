using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.Common;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Commands.Upload
{
    public record UploadSupervisionAttachmentCommand(int OwnerType, int OwnerId, int Kind, string? Caption, IUploadReader Upload, int? FindingId = null)
        : IRequest<SupervisionAttachmentDto>;
}
