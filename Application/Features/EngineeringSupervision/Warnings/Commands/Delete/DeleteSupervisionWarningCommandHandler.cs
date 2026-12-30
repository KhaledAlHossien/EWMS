using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Warnings.Commands.Delete
{
    public class DeleteSupervisionWarningCommandHandler : IRequestHandler<DeleteSupervisionWarningCommand, Unit>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionWarningCommandHandler(SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionWarningCommand request, CancellationToken ct)
        {
            await _documents.DeleteAsync(await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentKind.ContractorWarning));
            return Unit.Value;
        }
    }
}
