using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Queries.GetFile
{
    public record GetSupervisionAttachmentFileQuery(int Id) : IRequest<SupervisionFileDto>;
}
