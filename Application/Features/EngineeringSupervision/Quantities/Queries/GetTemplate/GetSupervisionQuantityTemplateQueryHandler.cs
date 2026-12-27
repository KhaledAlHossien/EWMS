using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetTemplate
{
    public class GetSupervisionQuantityTemplateQueryHandler : IRequestHandler<GetSupervisionQuantityTemplateQuery, SupervisionFileDto>
    {
        private readonly ISupervisionQuantitiesSpreadsheet _spreadsheet;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionQuantitySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionQuantityTemplateQueryHandler(ISupervisionQuantitiesSpreadsheet spreadsheet, SupervisionDocumentSupport documents,
            SupervisionQuantitySupport support, SupervisionKit kit)
        {
            _spreadsheet = spreadsheet;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionFileDto> Handle(GetSupervisionQuantityTemplateQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentRules.QuantityKinds);
            var dto = await _support.DetailAsync(document.Id, viewer, allItems: true);
            if (dto.Lines.Count == 0) throw new InvalidOperationException("العقد بلا بنود — لا قالب لمحضره");
            var title = $"{dto.Document.KindName} {dto.Document.Number} — {dto.Document.ProjectCode} {dto.Document.ProjectName} — "
                + $"من {dto.PeriodFrom:yyyy/MM/dd} إلى {dto.PeriodTo:yyyy/MM/dd} ({(dto.IsCumulative ? "كميات تراكمية من بداية العقد" : "كميات الفترة وحدها")})";
            return SupervisionFileDto.Excel($"{dto.Document.Number}.xlsx",
                _spreadsheet.Template(title, dto.Lines, survey: document.Kind == SupervisionDocumentKind.QuantitySurvey));
        }
    }
}
