using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Quantities
{
    /// <summary>ما تتشاركه عمليات محاضر الحصر: تطبيق النموذج والبنود، والـ DTO بالمتراكم وتنبيهاته</summary>
    public class SupervisionQuantitySupport
    {
        private readonly ISupervisionQuantityService _service;
        private readonly ISupervisionDocumentService _headers;
        private readonly ISupervisionContractService _contracts;
        private readonly SupervisionDocumentSupport _documents;

        public SupervisionQuantitySupport(ISupervisionQuantityService service, ISupervisionDocumentService headers, ISupervisionContractService contracts,
            SupervisionDocumentSupport documents)
        {
            _service = service;
            _headers = headers;
            _contracts = contracts;
            _documents = documents;
        }

        // ════════════════════ التطبيق ════════════════════

        /// <summary>محضر محفوظ يُحمَّل بسطوره (GetWithLinesAsync) قبل التطبيق</summary>
        public async Task ApplyAsync(SupervisionQuantityReportFormDto dto, SupervisionDocument document)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto.Source, dto.PaperNumber, dto.DocumentDate, dto.Summary);
            await _documents.SetPeopleAsync(document, dto.People);
            var survey = document.Kind == SupervisionDocumentKind.QuantitySurvey;
            if (survey) await _documents.SetMembersAsync(document, dto.Members);
            var report = document.QuantityReport!;
            report.StageNumber = survey ? null : dto.StageNumber;
            // الحصر الفعلي قياس ما على الأرض كله عند الاستلام
            report.IsFinal = survey || dto.IsFinal;
            report.IsCumulative = survey || dto.IsCumulative;
            report.PeriodFrom = dto.PeriodFrom.Date;
            report.PeriodTo = dto.PeriodTo.Date;
            report.ProgressPercent = dto.ProgressPercent;
            if (dto.Lines != null)
                ApplyLines(report, dto.Lines, (await _contracts.GetItemsAsync(document.ContractId!.Value)).Select(i => i.Id).ToHashSet(), survey);
        }

        /// <summary>القائمة كاملة: ما غاب عنها يُحذف، والبند مرة واحدة. ولكل نوع أعمدته: فريق المساحة للحصر الفعلي، والتنفيذ والإشراف لغيره</summary>
        public static void ApplyLines(SupervisionQuantityReport report, IEnumerable<SupervisionQuantityLineFormDto> lines, IReadOnlySet<int> contractItemIds, bool survey)
        {
            var forms = new Dictionary<int, SupervisionQuantityLineFormDto>();
            foreach (var form in lines)
            {
                if (!contractItemIds.Contains(form.ContractItemId)) throw new KeyNotFoundException("بند غير موجود في هذا العقد — أعد تحميل الصفحة");
                if (!forms.TryAdd(form.ContractItemId, form)) throw new InvalidOperationException("بند مكرر في المحضر — يُدرج مرة واحدة");
                if (form.ContractorQuantity == null && (survey ? form.SurveyQuantity : form.SupervisionQuantity ?? form.ExecutionQuantity) == null)
                    throw new InvalidOperationException(survey ? "بند بلا كمية: اكتب ما قاسه فريق المساحة (0 إن لم يُنفَّذ منه شيء)"
                        : "بند بلا كمية: كمية فريق المساحة للحصر الفعلي وحده");
            }
            report.Lines.RemoveAll(l => !forms.ContainsKey(l.ContractItemId));
            var saved = report.Lines.ToDictionary(l => l.ContractItemId);
            foreach (var (itemId, form) in forms)
            {
                if (!saved.TryGetValue(itemId, out var line)) report.Lines.Add(line = new SupervisionQuantityLine { ContractItemId = itemId });
                line.ExecutionQuantity = survey ? null : form.ExecutionQuantity;
                line.SupervisionQuantity = survey ? null : form.SupervisionQuantity;
                line.SurveyQuantity = survey ? form.SurveyQuantity : null;
                line.ContractorQuantity = form.ContractorQuantity;
                line.Note = SupervisionRules.Clean(form.Note);
            }
        }

        // ════════════════════ الـ DTO ════════════════════

        public async Task<List<SupervisionQuantityReportDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer) =>
            SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);

        /// <param name="allItems">يضيف بنود العقد التي لم تُكتب في المحضر (id = 0) بما نُفّذ منها قبله: لشاشة الإدخال وقالب Excel</param>
        public async Task<SupervisionQuantityReportDto> DetailAsync(int id, Viewer viewer, bool allItems = false)
        {
            var header = await _documents.HeaderAsync(id, viewer);
            var dto = (await _service.GetDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.QuantityReport);
            dto.Document = header;
            var contractId = header.Contract!.Id;
            var items = await _contracts.GetItemsAsync(contractId);
            var before = SupervisionQuantityRules.Totals(await _service.GetMeasuredAsync(contractId), (dto.PeriodTo, id));

            dto.Lines = await _service.GetLinesAsync(id);
            foreach (var line in dto.Lines)
                line.MeasuredQuantity = SupervisionQuantityRules.Measured(line.ExecutionQuantity, line.SupervisionQuantity, line.SurveyQuantity);
            if (header.Status != (int)SupervisionDocumentStatus.Archived && dto.Lines.Any(l => l.MeasuredQuantity != null))
            {
                // ما ستكون عليه النسبة والقيمة إن أُرشف الآن
                var totals = new Dictionary<int, decimal>(before);
                SupervisionQuantityRules.Add(totals, dto.IsCumulative, dto.Lines.Select(l => (l.ContractItemId, l.MeasuredQuantity)));
                (dto.MeasuredPercent, dto.ExecutedValue) = SupervisionQuantityRules.Progress(totals, items);
            }
            if (allItems) dto.Lines = WithMissing(dto.Lines, items);
            foreach (var line in dto.Lines)
            {
                line.PreviousQuantity = before.GetValueOrDefault(line.ContractItemId);
                line.TotalQuantity = line.MeasuredQuantity is not decimal measured ? line.PreviousQuantity
                    : dto.IsCumulative ? measured : line.PreviousQuantity + measured;
                line.OverrunQuantity = Math.Max(0, line.TotalQuantity - line.ContractQuantity);
            }
            AddWarnings(dto, await _service.GetPeriodsAsync(contractId), items.Count);
            return dto;
        }

        /// <summary>كل بنود العقد بترتيبها: المكتوب منها كما هو، والباقي سطراً فارغاً</summary>
        private static List<SupervisionQuantityLineDto> WithMissing(List<SupervisionQuantityLineDto> lines, List<SupervisionContractItemDto> items)
        {
            var written = lines.ToDictionary(l => l.ContractItemId);
            return items.Select(i => written.GetValueOrDefault(i.Id) ?? new SupervisionQuantityLineDto
            {
                ContractItemId = i.Id,
                Code = i.Code,
                Description = i.Description,
                Unit = i.Unit,
                ContractQuantity = i.CurrentQuantity
            }).ToList();
        }

        // ════════════════════ التنبيهات ════════════════════

        /// <summary>لا يمنع شيء منها الأرشفة: الورقة تُحفظ كما وُقّعت، وما لا يتسق منها يُذكر</summary>
        private static void AddWarnings(SupervisionQuantityReportDto dto, List<SupervisionReportPeriodRow> archived, int contractItems)
        {
            var warnings = dto.Document.Warnings;
            var survey = dto.Document.Kind == (int)SupervisionDocumentKind.QuantitySurvey;
            if (dto.Document.Contract!.CommencementDate is DateTime commencement && dto.PeriodFrom < commencement)
                warnings.Add($"الفترة تبدأ قبل مباشرة العقد ({commencement:yyyy/MM/dd})");
            if (survey && dto.Document.Contract.ActualEndDate is DateTime ended && dto.PeriodTo < ended)
                warnings.Add($"انتهى الحصر قبل انتهاء أعمال العقد ({ended:yyyy/MM/dd})");
            var others = archived.Where(p => p.DocumentId != dto.Document.Id).ToList();
            // يوم مشترك بين فترتين متتاليتين (31 الشهر) ليس تداخلاً
            if (!dto.IsCumulative && others.FirstOrDefault(p => !p.IsCumulative && p.PeriodFrom < dto.PeriodTo && p.PeriodTo > dto.PeriodFrom) is { } overlap)
                warnings.Add($"الفترة تتداخل مع المحضر {overlap.Number} ({overlap.PeriodFrom:yyyy/MM/dd} – {overlap.PeriodTo:yyyy/MM/dd}) — قد تُحسب كمية مرتين");
            if (others.FirstOrDefault(p => p.IsFinal) is { } final) warnings.Add($"للعقد محضر نهائي مؤرشف: {final.Number}");

            var lines = dto.Lines.Where(l => l.Id > 0).ToList();
            if (lines.Count == 0 && dto.ProgressPercent == null && !survey) warnings.Add("لا بنود في المحضر ولا نسبة إنجاز — لا أثر له في متابعة العقد");
            // بند لم يُقَس يبقى على كمية آخر محضر: يُذكر كي لا يُظن أنه حُصر
            if (survey && lines.Count > 0 && contractItems - lines.Count(l => l.MeasuredQuantity != null) is > 0 and var missing)
                warnings.Add($"بنود من العقد لم تُقَس في الحصر الفعلي: {missing}");
            Count(warnings, "بنود تجاوز المنفَّذ منها كمية العقد", lines.Where(l => l.OverrunQuantity > 0));
            Count(warnings, "بنود كتب كميتها المقاول وحده ولا تُحسب", lines.Where(l => l.MeasuredQuantity == null));
            Count(warnings, "بنود اختلف فيها قياس فريق التنفيذ عن قياس فريق الإشراف (المعتمد)",
                lines.Where(l => l.ExecutionQuantity != null && l.SupervisionQuantity != null && l.ExecutionQuantity != l.SupervisionQuantity));
            if (survey)
                Count(warnings, "بنود قاسها فريق المساحة أقل مما في محاضر الحصر السابقة", lines.Where(l => l.MeasuredQuantity < l.PreviousQuantity));
            else if (dto.IsCumulative)
                Count(warnings, "بنود كميتها التراكمية أقل مما قبلها (هل هي كميات الفترة وحدها؟)", lines.Where(l => l.MeasuredQuantity < l.PreviousQuantity));
            if (dto.ProgressPercent is decimal typed && dto.MeasuredPercent is decimal measured && Math.Abs(typed - measured) >= 1)
                warnings.Add($"نسبة الإنجاز المكتوبة ({SupervisionChanges.Number(typed)}%) غير المحسوبة من البنود ({SupervisionChanges.Number(measured)}%)");
        }

        /// <summary>«العنوان: 7 (1.10، 1.20، … )»</summary>
        private static void Count(List<string> warnings, string title, IEnumerable<SupervisionQuantityLineDto> lines)
        {
            const int shown = 5;
            var codes = lines.Select(l => l.Code).ToList();
            if (codes.Count > 0) warnings.Add($"{title}: {codes.Count} ({string.Join("، ", codes.Take(shown))}{(codes.Count > shown ? "، …" : string.Empty)})");
        }
    }
}
