using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderAwards.Commands.Update
{
    /// <summary>مسودة (أو مرفوض يعود مسودة)؛ عمليته ومحضر جلستها لا يتغيران</summary>
    public class UpdateSupervisionTenderAwardCommandHandler : IRequestHandler<UpdateSupervisionTenderAwardCommand, SupervisionTenderAwardDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionTenderAwardSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionTenderAwardCommandHandler(ISupervisionDocumentService service, SupervisionTenderSupport tenders, SupervisionDocumentSupport documents,
            SupervisionTenderAwardSupport support, SupervisionKit kit)
        {
            _service = service;
            _tenders = tenders;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderAwardDto> Handle(UpdateSupervisionTenderAwardCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.TenderAward);
            var before = await _support.DetailAsync(document, viewer);
            SupervisionTenderAwardSupport.Apply(request.Dto, document, await _tenders.LoadAsync(document.TenderId!.Value, viewer));
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document, viewer);
            var changes = SupervisionTenderAwardChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
