using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Commands.Delete
{
    public class DeleteSupervisionContractChangeCommandHandler : IRequestHandler<DeleteSupervisionContractChangeCommand, Unit>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionContractChangeCommandHandler(SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionContractChangeCommand request, CancellationToken ct)
        {
            await _documents.DeleteAsync(await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentKind.ChangeOrder));
            return Unit.Value;
        }
    }
}
