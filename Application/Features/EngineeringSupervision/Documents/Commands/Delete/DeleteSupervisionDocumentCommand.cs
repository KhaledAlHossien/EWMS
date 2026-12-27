using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Delete
{
    public record DeleteSupervisionDocumentCommand(int Id) : IRequest<Unit>;
}
