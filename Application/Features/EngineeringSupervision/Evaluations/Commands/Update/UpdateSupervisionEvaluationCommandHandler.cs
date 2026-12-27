using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Commands.Update
{
    /// <summary>مسودة (أو مرفوضة تعود مسودة)؛ وعقدها لا يتغير</summary>
    public class UpdateSupervisionEvaluationCommandHandler : IRequestHandler<UpdateSupervisionEvaluationCommand, SupervisionEvaluationDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionEvaluationService _evaluations;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionEvaluationSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionEvaluationCommandHandler(ISupervisionDocumentService service, ISupervisionEvaluationService evaluations,
            SupervisionDocumentSupport documents, SupervisionEvaluationSupport support, SupervisionKit kit)
        {
            _service = service;
            _evaluations = evaluations;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionEvaluationDto> Handle(UpdateSupervisionEvaluationCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.ContractorEvaluation);
            var before = await _support.DetailAsync(document.Id, viewer);
            await _evaluations.GetWithScoresAsync(document.Id);
            await _support.ApplyAsync(request.Dto, document);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            var changes = SupervisionEvaluationChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
