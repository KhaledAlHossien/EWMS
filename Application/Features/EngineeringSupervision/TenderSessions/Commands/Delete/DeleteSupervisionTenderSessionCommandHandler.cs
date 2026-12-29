using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Commands.Delete
{
    public class DeleteSupervisionTenderSessionCommandHandler : IRequestHandler<DeleteSupervisionTenderSessionCommand, Unit>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionTenderSessionCommandHandler(SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionTenderSessionCommand request, CancellationToken ct)
        {
            await _documents.DeleteAsync(await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentKind.TenderSession));
            return Unit.Value;
        }
    }
}
