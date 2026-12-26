using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Commands.Update
{
    public record UpdateSupervisionAttachmentCommand(int Id, SupervisionAttachmentFormDto Dto) : IRequest<SupervisionAttachmentDto>;
}
