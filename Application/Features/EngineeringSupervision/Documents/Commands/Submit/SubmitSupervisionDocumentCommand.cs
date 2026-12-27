using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Submit
{
    public record SubmitSupervisionDocumentCommand(int Id, byte[]? RowVersion) : IRequest<SupervisionDocumentDto>;
}
