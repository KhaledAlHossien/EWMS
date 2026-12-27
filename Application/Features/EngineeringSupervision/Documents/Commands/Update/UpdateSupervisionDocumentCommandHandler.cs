using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Update
{
    /// <summary>مسودة أو مرفوضة (تعود مسودة)؛ نوعها ومشروعها وعقدها لا يتغيرون</summary>
    public class UpdateSupervisionDocumentCommandHandler : IRequestHandler<UpdateSupervisionDocumentCommand, SupervisionDocumentDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionGeneralDocumentSupport _general;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionDocumentCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport support,
            SupervisionGeneralDocumentSupport general, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _general = general;
            _kit = kit;
        }

        public async Task<SupervisionDocumentDto> Handle(UpdateSupervisionDocumentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _support.LoadEditableAsync(request.Id, viewer);
            SupervisionGeneralDocumentSupport.EnsureGeneral(document);
            var before = await _support.HeaderAsync(document.Id, viewer);
            await _general.ApplyAsync(request.Dto, document);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.HeaderAsync(document.Id, viewer);
            var changes = SupervisionDocumentChanges.Between(before, after);
            if (changes.Any) await _support.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
