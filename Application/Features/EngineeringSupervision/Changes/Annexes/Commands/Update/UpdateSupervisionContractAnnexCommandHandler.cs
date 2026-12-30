using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Update
{
    /// <summary>مسودة (أو مرفوض يعود مسودة)؛ أمر تغييره لا يتغير</summary>
    public class UpdateSupervisionContractAnnexCommandHandler : IRequestHandler<UpdateSupervisionContractAnnexCommand, SupervisionContractAnnexDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionAnnexSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionContractAnnexCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionAnnexSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractAnnexDto> Handle(UpdateSupervisionContractAnnexCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.ContractAnnex);
            var before = await _documents.HeaderAsync(document.Id, viewer);
            SupervisionDocumentSupport.ApplyHeader(document, request.Dto);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document, viewer);
            var changes = SupervisionDocumentChanges.Between(before, after.Document);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
