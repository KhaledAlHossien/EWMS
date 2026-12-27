using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Update
{
    public record UpdateSupervisionDocumentCommand(int Id, SupervisionDocumentFormDto Dto) : IRequest<SupervisionDocumentDto>;
}
