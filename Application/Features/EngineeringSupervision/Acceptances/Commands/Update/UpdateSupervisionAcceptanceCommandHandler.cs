using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Commands.Update
{
    /// <summary>مسودة (أو مرفوض يعود مسودة)؛ نوعه وعقده لا يتغيران</summary>
    public class UpdateSupervisionAcceptanceCommandHandler : IRequestHandler<UpdateSupervisionAcceptanceCommand, SupervisionAcceptanceDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionAcceptanceSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionAcceptanceCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionAcceptanceSupport support,
            SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionAcceptanceDto> Handle(UpdateSupervisionAcceptanceCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionAcceptanceRules.Kinds);
            var before = await _support.DetailAsync(document.Id, viewer);
            await _support.ApplyAsync(request.Dto, document);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            var changes = SupervisionAcceptanceChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
