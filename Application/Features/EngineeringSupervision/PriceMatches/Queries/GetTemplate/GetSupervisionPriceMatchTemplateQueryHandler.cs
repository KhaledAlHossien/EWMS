using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Queries.GetTemplate
{
    public class GetSupervisionPriceMatchTemplateQueryHandler : IRequestHandler<GetSupervisionPriceMatchTemplateQuery, SupervisionFileDto>
    {
        private readonly ISupervisionPricesSpreadsheet _spreadsheet;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionPriceMatchSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionPriceMatchTemplateQueryHandler(ISupervisionPricesSpreadsheet spreadsheet, SupervisionDocumentSupport documents,
            SupervisionPriceMatchSupport support, SupervisionKit kit)
        {
            _spreadsheet = spreadsheet;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionFileDto> Handle(GetSupervisionPriceMatchTemplateQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.PriceMatch);
            var dto = await _support.DetailAsync(document.Id, viewer, allItems: true);
            var title = $"{dto.Document.KindName} {dto.Document.Number} — {dto.Document.ProjectCode} {dto.Document.ProjectName} — "
                + $"المعتمد من {dto.QuantityReportKindName} {dto.QuantityReportNumber} حتى {dto.MeasuredTo:yyyy/MM/dd}";
            return SupervisionFileDto.Excel($"{dto.Document.Number}.xlsx", _spreadsheet.Template(title, dto.Lines));
        }
    }
}
