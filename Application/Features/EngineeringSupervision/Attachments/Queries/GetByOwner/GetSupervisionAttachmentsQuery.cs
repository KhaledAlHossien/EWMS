using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Queries.GetByOwner
{
    public record GetSupervisionAttachmentsQuery(int OwnerType, int OwnerId) : IRequest<List<SupervisionAttachmentDto>>;
}
