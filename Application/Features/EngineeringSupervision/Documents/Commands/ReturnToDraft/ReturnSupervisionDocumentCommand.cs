using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.ReturnToDraft
{
    public record ReturnSupervisionDocumentCommand(int Id, SupervisionReasonDto Dto) : IRequest<SupervisionDocumentDto>;
}
