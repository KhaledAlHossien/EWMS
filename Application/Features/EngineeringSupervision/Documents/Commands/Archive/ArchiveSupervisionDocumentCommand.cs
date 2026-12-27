using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Archive
{
    public record ArchiveSupervisionDocumentCommand(int Id, byte[]? RowVersion) : IRequest<SupervisionDocumentDto>;
}
