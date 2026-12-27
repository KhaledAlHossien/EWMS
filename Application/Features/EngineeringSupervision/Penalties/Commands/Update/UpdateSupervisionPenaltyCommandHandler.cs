using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Commands.Update
{
    /// <summary>مسودة (أو مرفوض يعود مسودة)؛ تُحسب أرقامه من جديد، وعقده لا يتغير</summary>
    public class UpdateSupervisionPenaltyCommandHandler : IRequestHandler<UpdateSupervisionPenaltyCommand, SupervisionPenaltyDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionPenaltySupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionPenaltyCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionPenaltySupport support,
            SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionPenaltyDto> Handle(UpdateSupervisionPenaltyCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.PenaltyLetter);
            var before = await _support.DetailAsync(document, viewer);
            SupervisionPenaltySupport.Apply(request.Dto, document);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document, viewer);
            var changes = SupervisionPenaltyChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
