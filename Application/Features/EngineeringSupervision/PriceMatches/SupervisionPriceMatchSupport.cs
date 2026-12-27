using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Quantities;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.PriceMatches
{
    /// <summary>
    /// ما تتشاركه عمليات مطابقة الكشوف: تطبيق النموذج، وتجميد الكميات المعتمدة والأسعار عند الإرسال للتوقيع، والـ DTO بخلاصته
    /// وتنبيهاته. مسودة تُعرض بما ستُجمَّد عليه.
    /// </summary>
    public class SupervisionPriceMatchSupport
    {
        private readonly ISupervisionPriceMatchService _service;
        private readonly ISupervisionDocumentService _headers;
        private readonly ISupervisionQuantityService _quantities;
        private readonly ISupervisionContractService _contracts;
        private readonly SupervisionDocumentSupport _documents;

        public SupervisionPriceMatchSupport(ISupervisionPriceMatchService service, ISupervisionDocumentService headers, ISupervisionQuantityService quantities,
            ISupervisionContractService contracts, SupervisionDocumentSupport documents)
        {
            _service = service;
            _headers = headers;
            _quantities = quantities;
            _contracts = contracts;
            _documents = documents;
        }

        // ════════════════════ التطبيق ════════════════════

        /// <summary>مطابقة محفوظة تُحمَّل ببنودها (GetWithLinesAsync) قبل التطبيق</summary>
        public async Task ApplyAsync(SupervisionPriceMatchFormDto dto, SupervisionDocument document)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            var (match, contractId) = (document.PriceMatch!, document.ContractId!.Value);
            var report = await ReportAsync(contractId, dto.QuantityReportId ?? match.QuantityReportId);
            match.QuantityReportId = report.DocumentId;
            match.StatementsCount = dto.StatementsCount;
            match.FinalStatementNumber = SupervisionRules.Clean(dto.FinalStatementNumber);
            match.FinalStatementDate = dto.FinalStatementDate?.Date;

            var items = await _contracts.GetItemsAsync(contractId);
            if (items.Count == 0) throw new InvalidOperationException("العقد بلا بنود — مطابقة الكشوف لعقد له بنود بأسعارها");
            var statements = dto.Lines == null ? Saved(match) : SupervisionPriceMatchRules.Statements(dto.Lines, items.Select(i => i.Id).ToHashSet());
            await FillAsync(match, contractId, report.PeriodTo, items, statements);
        }

        /// <summary>كميات الكشوف من ملف Excel تحل محل ما كُتب منها</summary>
        public async Task ApplyStatementsAsync(SupervisionDocument document, SupervisionPriceMatch match, IReadOnlyList<SupervisionContractItemDto> items,
            IEnumerable<SupervisionPriceMatchLineFormDto> lines) =>
            await FillAsync(match, document.ContractId!.Value, match.QuantityReport.PeriodTo, items,
                SupervisionPriceMatchRules.Statements(lines, items.Select(i => i.Id).ToHashSet()));

        /// <summary>عند الإرسال للتوقيع: الكميات المعتمدة والأسعار كما هي الآن (قد يُؤرشف محضر أقدم أو يُعاد بعد كتابة المسودة)</summary>
        public async Task FreezeAsync(SupervisionDocument document)
        {
            var match = (await _service.GetWithLinesAsync(document.Id))!;
            var contractId = document.ContractId!.Value;
            await FillAsync(match, contractId, match.QuantityReport.PeriodTo, await _contracts.GetItemsAsync(contractId), Saved(match));
            if (match.Lines.Count == 0) throw new InvalidOperationException(SupervisionPriceMatchRules.NoLines);
        }

        private async Task FillAsync(SupervisionPriceMatch match, int contractId, DateTime measuredTo, IReadOnlyList<SupervisionContractItemDto> items,
            IReadOnlyDictionary<int, (decimal Quantity, string? Note)> statements) =>
            SupervisionPriceMatchRules.Write(match, SupervisionPriceMatchRules.Rows(items, await ApprovedAsync(contractId, measuredTo, match.QuantityReportId), statements));

        private static Dictionary<int, (decimal Quantity, string? Note)> Saved(SupervisionPriceMatch match) =>
            match.Lines.ToDictionary(l => l.ContractItemId, l => (l.StatementsQuantity, l.Note));

        private async Task<Dictionary<int, decimal>> ApprovedAsync(int contractId, DateTime measuredTo, int reportId) =>
            SupervisionQuantityRules.TotalsThrough(await _quantities.GetMeasuredAsync(contractId), measuredTo, reportId);

        /// <summary>تقرير الكميات المعتمد: المختار، وإلا آخر حصر فعلي مؤرشف، وإلا آخر محضر حصر</summary>
        private async Task<SupervisionReportPeriodRow> ReportAsync(int contractId, int chosenId)
        {
            var archived = await _quantities.GetPeriodsAsync(contractId);
            if (archived.Count == 0)
                throw new InvalidOperationException("لا تقرير كميات مؤرشف لهذا العقد — أرشف الحصر الفعلي أو محضر الحصر النهائي أولاً");
            if (chosenId <= 0) return Latest(archived);
            return archived.FirstOrDefault(r => r.DocumentId == chosenId)
                ?? throw new InvalidOperationException("تقرير الكميات المختار ليس من محاضر الحصر المؤرشفة لهذا العقد — اختر غيره");
        }

        private static SupervisionReportPeriodRow Latest(List<SupervisionReportPeriodRow> archived) =>
            archived.LastOrDefault(r => r.Kind == SupervisionDocumentKind.QuantitySurvey) ?? archived[^1];

        // ════════════════════ الـ DTO ════════════════════

        private static void Complete(SupervisionPriceMatchDto dto)
        {
            dto.QuantityReportKindName = SupervisionRules.Name((SupervisionDocumentKind)dto.QuantityReportKind);
            dto.CurrencyName = SupervisionRules.Name((SupervisionCurrency)dto.Currency);
        }

        public async Task<List<SupervisionPriceMatchDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer)
        {
            var items = SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);
            items.ForEach(Complete);
            return items;
        }

        /// <param name="allItems">يضيف بنود العقد التي ليست في المطابقة (id = 0): لشاشة الإدخال وقالب Excel</param>
        public async Task<SupervisionPriceMatchDto> DetailAsync(int id, Viewer viewer, bool allItems = false)
        {
            var header = await _documents.HeaderAsync(id, viewer);
            var dto = (await _service.GetDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.PriceMatch);
            dto.Document = header;
            Complete(dto);
            dto.Lines = await _service.GetLinesAsync(id);

            var contractId = header.Contract!.Id;
            var editable = SupervisionDocumentRules.IsEditable((SupervisionDocumentStatus)header.Status);
            if (editable || allItems) dto.Lines = await CurrentLinesAsync(dto, contractId, editable, allItems);
            SupervisionPriceMatchRules.Summarize(dto);
            if (allItems) dto.LinesCount = dto.Lines.Count(l => l.Id > 0);
            await AddWarningsAsync(dto, contractId, editable);
            return dto;
        }

        /// <summary>مسودة: بالمعتمد والأسعار الآن. ومجمَّدة: كما حُفظت، ومعها بنود العقد الباقية بلا أرقام</summary>
        private async Task<List<SupervisionPriceMatchLineDto>> CurrentLinesAsync(SupervisionPriceMatchDto dto, int contractId, bool editable, bool allItems)
        {
            var items = await _contracts.GetItemsAsync(contractId);
            var saved = dto.Lines.ToDictionary(l => l.ContractItemId);
            var approved = editable ? await ApprovedAsync(contractId, dto.MeasuredTo, dto.QuantityReportId) : [];
            var statements = saved.ToDictionary(l => l.Key, l => (l.Value.StatementsQuantity, l.Value.Note));
            return SupervisionPriceMatchRules.Rows(items, approved, statements, allItems)
                .Select(r => !editable && saved.TryGetValue(r.Item.Id, out var frozen) ? frozen
                    : SupervisionPriceMatchRules.ToDto(r, saved.GetValueOrDefault(r.Item.Id)?.Id ?? 0))
                .ToList();
        }

        // ════════════════════ التنبيهات ════════════════════

        private async Task AddWarningsAsync(SupervisionPriceMatchDto dto, int contractId, bool editable)
        {
            var warnings = dto.Document.Warnings;
            if (dto.FinalStatementNumber == null) warnings.Add("لم يُكتب رقم الكشف المالي النهائي");
            Count(warnings, "بنود نُفّذت ولم ترد في الكشوف", dto.Lines.Where(l => l.ApprovedQuantity > 0 && l.StatementsQuantity == 0));
            Count(warnings, "بنود في الكشوف ولا كمية معتمدة لها ميدانياً", dto.Lines.Where(l => l.ApprovedQuantity == 0 && l.StatementsQuantity > 0));
            if (!editable) return;

            // لا يعني إلا المسودة: المرسلة والمؤرشفة أرقامها ثابتة
            if (!dto.QuantityReportArchived) warnings.Add($"{dto.QuantityReportKindName} {dto.QuantityReportNumber} لم يعد مؤرشفاً — اختر تقرير كميات مؤرشفاً");
            else if (Latest(await _quantities.GetPeriodsAsync(contractId)) is { } latest && latest.DocumentId != dto.QuantityReportId)
                warnings.Add($"للعقد تقرير كميات أحدث: {SupervisionRules.Name(latest.Kind)} {latest.Number}");
            if (await _headers.GetOtherAsync(contractId, SupervisionDocumentKind.PriceMatch, dto.Document.Id) is { } other)
                warnings.Add($"للعقد مطابقة كشوف أخرى: {other.Number} ({SupervisionRules.Name(other.Status)})");
        }

        /// <summary>«العنوان: 7 (1.10، 1.20، … )»</summary>
        private static void Count(List<string> warnings, string title, IEnumerable<SupervisionPriceMatchLineDto> lines)
        {
            const int shown = 5;
            var codes = lines.Select(l => l.Code).ToList();
            if (codes.Count > 0) warnings.Add($"{title}: {codes.Count} ({string.Join("، ", codes.Take(shown))}{(codes.Count > shown ? "، …" : string.Empty)})");
        }
    }
}
