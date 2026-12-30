using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Warnings.Commands.Update
{
    /// <summary>مسودة (أو مرفوض يعود مسودة)؛ عقده لا يتغير</summary>
    public class UpdateSupervisionWarningCommandHandler : IRequestHandler<UpdateSupervisionWarningCommand, SupervisionWarningDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionWarningSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionWarningCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionWarningSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionWarningDto> Handle(UpdateSupervisionWarningCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.ContractorWarning);
            var before = await _support.DetailAsync(document, viewer);
            SupervisionWarningSupport.Apply(request.Dto, document);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document, viewer);
            var changes = SupervisionWarningChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
