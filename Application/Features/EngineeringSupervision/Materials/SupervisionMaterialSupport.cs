using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Materials
{
    /// <summary>ما تتشاركه عمليات تقارير مطابقة المواد: تطبيق النموذج والمواد، والـ DTO بفروقه وتنبيهاته</summary>
    public class SupervisionMaterialSupport
    {
        private readonly ISupervisionMaterialService _service;
        private readonly ISupervisionDocumentService _headers;
        private readonly SupervisionDocumentSupport _documents;

        public SupervisionMaterialSupport(ISupervisionMaterialService service, ISupervisionDocumentService headers, SupervisionDocumentSupport documents)
        {
            _service = service;
            _headers = headers;
            _documents = documents;
        }

        // ════════════════════ التطبيق ════════════════════

        /// <summary>تقرير محفوظ يُحمَّل بمواده (GetWithLinesAsync) قبل التطبيق</summary>
        public async Task ApplyAsync(SupervisionMaterialReportFormDto dto, SupervisionDocument document, Viewer viewer)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto.Source, dto.PaperNumber, dto.DocumentDate, dto.Summary);
            await _documents.SetPeopleAsync(document, dto.People);
            var report = document.MaterialReport!;
            report.WarehouseName = SupervisionRules.Clean(dto.WarehouseName);
            report.ReceivedByName = SupervisionRules.Clean(dto.ReceivedByName);
            report.ReceivedDate = dto.ReceivedDate?.Date;
            report.WithdrawalReportNumber = SupervisionRules.Clean(dto.WithdrawalReportNumber);
            report.WithdrawalReportDate = dto.WithdrawalReportDate?.Date;
            report.ControlReportNumber = SupervisionRules.Clean(dto.ControlReportNumber);
            report.ControlReportDate = dto.ControlReportDate?.Date;
            report.QuantityReportId = await QuantityReportAsync(dto.QuantityReportId, document.ContractId!.Value, viewer);
            if (dto.Lines != null) ApplyLines(report, dto.Lines);
        }

        private async Task<int?> QuantityReportAsync(int? id, int contractId, Viewer viewer)
        {
            if (id is not > 0) return null;
            var header = (await _headers.GetDtosAsync([id.Value], viewer.Id)).GetValueOrDefault(id.Value);
            if (header?.Kind != (int)SupervisionDocumentKind.QuantityReport || header.Contract?.Id != contractId)
                throw new KeyNotFoundException("محضر الحصر المذكور غير موجود على هذا العقد");
            return id;
        }

        /// <summary>المواد كاملة بترتيبها؛ السطر المحفوظ يأخذ ما صار في موضعه</summary>
        public static void ApplyLines(SupervisionMaterialReport report, IReadOnlyList<SupervisionMaterialLineFormDto> lines)
        {
            for (var i = 0; i < lines.Count; i++)
            {
                if (i == report.Lines.Count) report.Lines.Add(new SupervisionMaterialLine());
                var (line, form) = (report.Lines[i], lines[i]);
                line.SortOrder = i + 1;
                line.MaterialCode = SupervisionRules.Clean(form.MaterialCode);
                line.Material = form.Material.Trim();
                line.Unit = form.Unit.Trim();
                line.WithdrawnQuantity = form.WithdrawnQuantity;
                line.ExecutedQuantity = form.ExecutedQuantity;
                line.ReturnedQuantity = form.ReturnedQuantity;
                line.UnitPrice = form.UnitPrice;
                line.ProposedAction = SupervisionRules.Clean(form.ProposedAction);
            }
            if (report.Lines.Count > lines.Count) report.Lines.RemoveRange(lines.Count, report.Lines.Count - lines.Count);
        }

        public static decimal Difference(decimal withdrawn, decimal executed, decimal returned) => withdrawn - executed - returned;

        // ════════════════════ الـ DTO ════════════════════

        public async Task<List<SupervisionMaterialReportDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer)
        {
            var reports = await _service.GetDtosAsync(headers.Select(h => h.Id).ToList());
            List<SupervisionMaterialReportDto> items = [];
            foreach (var header in headers)
            {
                if (!reports.TryGetValue(header.Id, out var report)) continue;   // حُذف بين القراءتين
                report.Document = SupervisionDocumentSupport.Complete(header, viewer);
                items.Add(report);
            }
            return items;
        }

        public async Task<SupervisionMaterialReportDto> DetailAsync(int id, Viewer viewer)
        {
            var header = await _documents.HeaderAsync(id, viewer);
            var dto = (await _service.GetDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.MaterialReport);
            dto.Document = header;
            dto.Lines = await _service.GetLinesAsync(id);
            foreach (var line in dto.Lines)
            {
                line.DifferenceQuantity = Difference(line.WithdrawnQuantity, line.ExecutedQuantity, line.ReturnedQuantity);
                line.DifferenceValue = line.UnitPrice is decimal price ? SupervisionRules.LineTotal(line.DifferenceQuantity, price) : null;
            }
            await AddWarningsAsync(dto, viewer);
            return dto;
        }

        private async Task AddWarningsAsync(SupervisionMaterialReportDto dto, Viewer viewer)
        {
            var warnings = dto.Document.Warnings;
            if (dto.Lines.Count == 0) warnings.Add("لا مواد في التقرير");
            Count(warnings, "مواد فيها فرق بلا إجراء مقترح", dto.Lines.Where(l => l.DifferenceQuantity != 0 && l.ProposedAction == null));
            Count(warnings, "مواد زاد المنفَّذ والمعاد منها على المسحوب", dto.Lines.Where(l => l.DifferenceQuantity < 0));
            if (dto.QuantityReportId is int reportId
                && (await _headers.GetDtosAsync([reportId], viewer.Id)).GetValueOrDefault(reportId)?.Status == (int)SupervisionDocumentStatus.Draft)
                warnings.Add($"محضر الحصر {dto.QuantityReportNumber} ما زال مسودة لم تُؤرشف");
        }

        private static void Count(List<string> warnings, string title, IEnumerable<SupervisionMaterialLineDto> lines)
        {
            const int shown = 3;
            var names = lines.Select(l => SupervisionItemRules.Short(l.Material, 40)).ToList();
            if (names.Count > 0) warnings.Add($"{title}: {names.Count} ({string.Join("، ", names.Take(shown))}{(names.Count > shown ? "، …" : string.Empty)})");
        }
    }
}
