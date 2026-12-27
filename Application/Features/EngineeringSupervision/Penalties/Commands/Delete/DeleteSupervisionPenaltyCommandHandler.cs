using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Commands.Delete
{
    public class DeleteSupervisionPenaltyCommandHandler : IRequestHandler<DeleteSupervisionPenaltyCommand, Unit>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionPenaltyCommandHandler(SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionPenaltyCommand request, CancellationToken ct)
        {
            await _documents.DeleteAsync(await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentKind.PenaltyLetter));
            return Unit.Value;
        }
    }
}
