using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Commands.Delete
{
    public class DeleteSupervisionEvaluationCommandHandler : IRequestHandler<DeleteSupervisionEvaluationCommand, Unit>
    {
        private readonly ISupervisionEvaluationService _evaluations;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionEvaluationCommandHandler(ISupervisionEvaluationService evaluations, SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _evaluations = evaluations;
            _documents = documents;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionEvaluationCommand request, CancellationToken ct)
        {
            var document = await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentKind.ContractorEvaluation);
            await _evaluations.GetWithScoresAsync(document.Id);   // علاماتها تُحذف معها
            await _documents.DeleteAsync(document);
            return Unit.Value;
        }
    }
}
