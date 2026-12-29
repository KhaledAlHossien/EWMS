using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Commands.Update
{
    /// <summary>مسودة (أو مرفوض يعود مسودة)؛ عمليته ومرحلته لا تتغيران</summary>
    public class UpdateSupervisionTenderSessionCommandHandler : IRequestHandler<UpdateSupervisionTenderSessionCommand, SupervisionTenderSessionDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionTenderSessionSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionTenderSessionCommandHandler(ISupervisionDocumentService service, SupervisionTenderSupport tenders, SupervisionDocumentSupport documents,
            SupervisionTenderSessionSupport support, SupervisionKit kit)
        {
            _service = service;
            _tenders = tenders;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderSessionDto> Handle(UpdateSupervisionTenderSessionCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.TenderSession);
            var before = await _support.DetailAsync(document.Id, viewer);
            await _support.ApplyAsync(request.Dto, document, await _tenders.LoadAsync(document.TenderId!.Value, viewer));
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            var changes = SupervisionTenderSessionChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
