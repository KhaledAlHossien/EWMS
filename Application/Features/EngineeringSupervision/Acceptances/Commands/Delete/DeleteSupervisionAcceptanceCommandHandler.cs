using Application.Features.EngineeringSupervision.Documents;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Commands.Delete
{
    public class DeleteSupervisionAcceptanceCommandHandler : IRequestHandler<DeleteSupervisionAcceptanceCommand, Unit>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionAcceptanceCommandHandler(SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionAcceptanceCommand request, CancellationToken ct)
        {
            await _documents.DeleteAsync(await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionAcceptanceRules.Kinds));
            return Unit.Value;
        }
    }
}
