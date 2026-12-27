using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Queries.GetTemplate
{
    public class GetSupervisionMaterialTemplateQueryHandler : IRequestHandler<GetSupervisionMaterialTemplateQuery, SupervisionFileDto>
    {
        private readonly ISupervisionMaterialsSpreadsheet _spreadsheet;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionMaterialSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionMaterialTemplateQueryHandler(ISupervisionMaterialsSpreadsheet spreadsheet, SupervisionDocumentSupport documents,
            SupervisionMaterialSupport support, SupervisionKit kit)
        {
            _spreadsheet = spreadsheet;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionFileDto> Handle(GetSupervisionMaterialTemplateQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentRules.MaterialKinds);
            var dto = await _support.DetailAsync(document.Id, viewer);
            var title = $"{dto.Document.KindName} {dto.Document.Number} — {dto.Document.ProjectCode} {dto.Document.ProjectName}";
            return SupervisionFileDto.Excel($"{dto.Document.Number}.xlsx", _spreadsheet.Template(title, dto.Lines));
        }
    }
}
