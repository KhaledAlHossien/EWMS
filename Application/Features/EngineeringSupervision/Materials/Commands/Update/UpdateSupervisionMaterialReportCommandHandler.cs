using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Commands.Update
{
    /// <summary>مسودة (أو مرفوضة تعود مسودة)؛ نوعها وعقدها لا يتغيران</summary>
    public class UpdateSupervisionMaterialReportCommandHandler : IRequestHandler<UpdateSupervisionMaterialReportCommand, SupervisionMaterialReportDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionMaterialService _materials;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionMaterialSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionMaterialReportCommandHandler(ISupervisionDocumentService service, ISupervisionMaterialService materials,
            SupervisionDocumentSupport documents, SupervisionMaterialSupport support, SupervisionKit kit)
        {
            _service = service;
            _materials = materials;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionMaterialReportDto> Handle(UpdateSupervisionMaterialReportCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentRules.MaterialKinds);
            var before = await _support.DetailAsync(document.Id, viewer);
            await _materials.GetWithLinesAsync(document.Id);
            await _support.ApplyAsync(request.Dto, document, viewer);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            var changes = SupervisionMaterialChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
