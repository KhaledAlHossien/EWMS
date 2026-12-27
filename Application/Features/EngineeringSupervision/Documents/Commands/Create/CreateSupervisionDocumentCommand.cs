using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Create
{
    public record CreateSupervisionDocumentCommand(SupervisionDocumentFormDto Dto) : IRequest<SupervisionDocumentDto>;
}
