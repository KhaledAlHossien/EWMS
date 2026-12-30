using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Commands.Update
{
    /// <summary>مسودة (أو مرفوض يعود مسودة)؛ يُقاس أثره من جديد، وعقده لا يتغير</summary>
    public class UpdateSupervisionContractChangeCommandHandler : IRequestHandler<UpdateSupervisionContractChangeCommand, SupervisionContractChangeDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionChangeSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionContractChangeCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionChangeSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractChangeDto> Handle(UpdateSupervisionContractChangeCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.ChangeOrder);
            var before = await _support.DetailAsync(document, viewer);
            await _support.ApplyAsync(request.Dto, document);
            if (before.Annex is { } annex && !SupervisionChangeRules.ChangesContract(document.Change!))
                throw new InvalidOperationException($"للأمر ملحق عقد {annex.Number}، والأيام المبررة وحدها لا ملحق لها — احذف الملحق أولاً");
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document, viewer);
            var changes = SupervisionChangeLog.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
