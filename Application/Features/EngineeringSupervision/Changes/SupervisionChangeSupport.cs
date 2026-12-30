using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Quantities;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Changes
{
    /// <summary>ما تتشاركه عمليات أوامر التغيير: تطبيق النموذج على العقد كما هو الآن، والـ DTO بأثره وتنبيهاته وأعلامه</summary>
    public class SupervisionChangeSupport
    {
        private readonly ISupervisionChangeService _service;
        private readonly ISupervisionContractService _contracts;
        private readonly ISupervisionBoqService _boqs;
        private readonly ISupervisionQuantityService _quantities;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionChangeMeter _meter;

        public SupervisionChangeSupport(ISupervisionChangeService service, ISupervisionContractService contracts, ISupervisionBoqService boqs,
            ISupervisionQuantityService quantities, SupervisionDocumentSupport documents, SupervisionChangeMeter meter)
        {
            _service = service;
            _contracts = contracts;
            _boqs = boqs;
            _quantities = quantities;
            _documents = documents;
            _meter = meter;
        }

        // ════════════════════ النموذج ════════════════════

        /// <summary>يكتب النموذج على الأمر ويقيسه، ويرفض ما لا يقبله العقد</summary>
        public async Task ApplyAsync(SupervisionContractChangeFormDto dto, SupervisionDocument document)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            var change = document.Change!;
            change.RequestedBy = (SupervisionChangeRequester)dto.RequestedBy;
            change.Reason = (dto.Reason ?? string.Empty).Trim();
            await ApplyEffectAsync(dto, document);
        }

        /// <summary>الأثر وحده: بنوده وأيامه وقراره الاستثنائي (للحفظ وللمعاينة)</summary>
        public async Task ApplyEffectAsync(SupervisionContractChangeFormDto dto, SupervisionDocument document)
        {
            var change = document.Change!;
            var contract = (await _contracts.GetByIdAsync(document.ContractId!.Value, withItems: true))!;
            change.ExtensionDays = dto.ExtensionDays;
            change.JustifiedDays = dto.JustifiedDays;
            change.ExceptionalDecision = SupervisionRules.Clean(dto.ExceptionalDecision);
            change.ExceptionalReason = SupervisionRules.Clean(dto.ExceptionalReason);
            if (!SupervisionChangeRules.IsLumpSum(contract))
            {
                if (dto.ValueChange is not (null or 0) && dto.Lines is not { Count: > 0 })
                    throw new InvalidOperationException("للعقد بنود — قيمة الأمر تُحسب منها: اكتب ما زاد فيها أو نقص بدل المبلغ");
                await ApplyLinesAsync(dto.Lines ?? [], change, contract);
            }
            else
            {
                if (dto.Lines is { Count: > 0 }) throw new InvalidOperationException("العقد بقيمة إجمالية بلا بنود — اكتب مبلغ التغيير بدل البنود");
                change.ValueChange = dto.ValueChange ?? 0;
            }
            SupervisionChangeRules.Measure(change, contract);
            if (SupervisionChangeRules.FormProblem(change, contract) is string problem) throw new InvalidOperationException(problem);
        }

        /// <summary>بند العقد يبقى سطره نفسه بين الحفظين (الفهرس الفريد لا يقبله مرتين ولو لحظة)، والبنود الجديدة تُكتب من جديد</summary>
        private async Task ApplyLinesAsync(IReadOnlyList<SupervisionContractChangeLineFormDto> forms, SupervisionContractChange change, SupervisionContract contract)
        {
            var newIds = forms.Where(f => f.ContractItemId is not > 0 && f.BoqItemId is > 0).Select(f => f.BoqItemId!.Value).Distinct().ToList();
            var boqItems = newIds.Count == 0 ? [] : (await _boqs.GetItemsAsync(newIds)).ToDictionary(i => i.Id);
            var items = contract.Items.ToDictionary(i => i.Id);
            var inContract = contract.Items.Where(i => i.BoqItemId != null).ToDictionary(i => i.BoqItemId!.Value, i => i.Code);
            var saved = change.Lines.Where(l => !l.IsNew).ToDictionary(l => l.ContractItemId!.Value);
            HashSet<int> seen = [], seenBoq = [];
            List<SupervisionContractChangeLine> lines = [];
            for (var n = 0; n < forms.Count; n++)
            {
                var (form, place) = (forms[n], $"البند {n + 1}");
                SupervisionContractChangeLine line;
                if (form.ContractItemId is int itemId and > 0)
                {
                    if (!items.TryGetValue(itemId, out var item)) throw new KeyNotFoundException($"{place}: غير موجود في هذا العقد — أعد تحميل الصفحة ثم أعد المحاولة");
                    if (!seen.Add(itemId)) throw new InvalidOperationException($"{place}: «{item.Code}» مكرر — يُدرج مرة واحدة في الأمر");
                    line = saved.GetValueOrDefault(itemId) ?? new SupervisionContractChangeLine { ContractItemId = itemId, ContractItem = item };
                }
                else
                {
                    line = new SupervisionContractChangeLine { UnitPrice = form.UnitPrice!.Value, PriceReason = form.PriceReason!.Trim() };
                    if (form.BoqItemId is int boqItemId and > 0)
                    {
                        if (!boqItems.TryGetValue(boqItemId, out var boq) || boq.Boq.ProjectId != contract.ProjectId)
                            throw new KeyNotFoundException($"{place}: غير موجود في جدول كميات هذا المشروع");
                        if (inContract.TryGetValue(boqItemId, out var code)) throw new InvalidOperationException($"{place}: «{code}» موجود في العقد — اكتب ما زاد في كميته بدل إضافته");
                        if (!boq.Boq.IsCurrent)
                            throw new InvalidOperationException($"{place}: «{boq.Code}» من النسخة V{boq.Boq.VersionNumber} — اختره من النسخة المعمول بها من جدول الكميات");
                        if (!seenBoq.Add(boqItemId)) throw new InvalidOperationException($"{place}: «{boq.Code}» مكرر — يُدرج مرة واحدة في الأمر");
                        (line.BoqItemId, line.Code, line.Description, line.Unit) = (boqItemId, boq.Code, boq.Description, boq.Unit);
                    }
                    else
                    {
                        (line.Code, line.Description, line.Unit) = (form.Code!.Trim(), form.Description!.Trim(), form.Unit!.Trim());
                    }
                }
                line.SortOrder = n + 1;
                line.QuantityChange = form.QuantityChange;
                lines.Add(line);
            }
            change.Lines.RemoveAll(l => !lines.Contains(l));
            change.Lines.AddRange(lines.Where(l => !change.Lines.Contains(l)));
        }

        // ════════════════════ الـ DTO ════════════════════

        /// <summary>المحسوب من الحقول المقروءة، في القائمة والتفاصيل</summary>
        /// <param name="limitPercent">حد أوامر التغيير في شروط العقد</param>
        private static void Complete(SupervisionChangeCalculationDto dto, DateTime? commencement, decimal limitPercent, decimal increases, decimal decreases)
        {
            dto.CurrencyName = SupervisionRules.Name((SupervisionCurrency)dto.Currency);
            dto.ValueAfter = dto.ValueBefore + dto.ValueChange;
            dto.DurationAfter = dto.DurationBefore + dto.ExtensionDays;
            dto.PlannedEndBefore = SupervisionRules.PlannedEnd(commencement, dto.DurationBefore);
            dto.PlannedEndAfter = SupervisionRules.PlannedEnd(commencement, dto.DurationAfter);
            dto.Limit = SupervisionChangeRules.Limit(dto.ContractValue, limitPercent, increases, decreases);
        }

        private static void Complete(SupervisionContractChangeDto dto, Viewer viewer)
        {
            Complete(dto, dto.Document.Contract?.CommencementDate, dto.Limit.LimitPercent, dto.Limit.Increases, dto.Limit.Decreases);
            dto.RequestedByName = SupervisionRules.Name((SupervisionChangeRequester)dto.RequestedBy);
            var archived = dto.Document.Status == (int)SupervisionDocumentStatus.Archived;
            dto.CanAddAnnex = archived && dto.NeedsJustification && dto.Annex == null && SupervisionDocumentSupport.IsOpen(dto.Document)
                && SupervisionRules.Can(viewer, SupervisionPermissions.CreateChange, dto.Document.BranchId)
                && dto.Document.Contract is { } contract
                && SupervisionDocumentRules.CreateProblem(SupervisionDocumentKind.ContractAnnex, (SupervisionContractStatus)contract.Status, contract.CommencementDate, contract.ActualEndDate) == null;
        }

        /// <summary>أثر الأمر من كيانه بعد قياسه، ببنوده</summary>
        private async Task FillAsync(SupervisionChangeCalculationDto dto, SupervisionContractChange change, SupervisionContract contract, Viewer viewer)
        {
            dto.Currency = (int)contract.Currency;
            dto.ContractValue = contract.Value;
            (dto.ValueBefore, dto.ValueChange) = (change.ValueBefore, change.ValueChange);
            (dto.DurationBefore, dto.ExtensionDays, dto.JustifiedDays) = (change.DurationBefore, change.ExtensionDays, change.JustifiedDays);
            dto.NeedsJustification = SupervisionChangeRules.ChangesContract(change);
            dto.Lines = change.Lines.OrderBy(l => l.SortOrder).Select(l => new SupervisionContractChangeLineDto
            {
                ContractItemId = l.ContractItemId,
                BoqItemId = l.IsNew ? l.BoqItemId : l.ContractItem!.BoqItemId,
                IsNew = l.IsNew,
                Code = l.Code ?? l.ContractItem!.Code,
                Description = l.Description ?? l.ContractItem!.Description,
                Unit = l.Unit ?? l.ContractItem!.Unit,
                QuantityBefore = l.QuantityBefore,
                QuantityChange = l.QuantityChange,
                QuantityAfter = l.QuantityBefore + l.QuantityChange,
                UnitPrice = l.UnitPrice,
                ValueChange = SupervisionChangeRules.LineValue(l),
                PriceReason = l.PriceReason
            }).ToList();
            await AddEstimatesAsync(dto.Lines, viewer);
            Complete(dto, contract.CommencementDate, contract.ChangeLimitPercent, change.IncreasesAfter, change.DecreasesAfter);
        }

        /// <summary>السعر التقديري بجانب سعر البند الجديد، لمن يراه وحده</summary>
        private async Task AddEstimatesAsync(List<SupervisionContractChangeLineDto> lines, Viewer viewer)
        {
            var ids = lines.Where(l => l.IsNew && l.BoqItemId != null).Select(l => l.BoqItemId!.Value).ToList();
            if (ids.Count == 0 || !viewer.Has(SupervisionPermissions.ViewEstimatedPrices)) return;
            var items = (await _boqs.GetItemsAsync(ids)).ToDictionary(i => i.Id);
            foreach (var line in lines.Where(l => l.IsNew && l.BoqItemId != null))
            {
                if (items.GetValueOrDefault(line.BoqItemId!.Value) is not { EstimatedUnitPrice: decimal estimate } item) continue;
                (line.EstimatedUnitPrice, line.EstimatedCurrencyName) = (estimate, SupervisionRules.Name(item.Boq.Currency));
            }
        }

        public async Task<List<SupervisionContractChangeDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer)
        {
            var items = SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);
            items.ForEach(i => Complete(i, viewer));
            return items;
        }

        public async Task<SupervisionContractChangeDto> DetailAsync(SupervisionDocument document, Viewer viewer)
        {
            var dto = await RowAsync(document.Id);
            dto.Document = await _documents.HeaderAsync(document.Id, viewer);
            await FillAsync(dto, document, viewer);
            if (dto.Document.Status != (int)SupervisionDocumentStatus.Cancelled) dto.Document.Warnings.AddRange(await WarningsAsync(dto, document));
            return dto;
        }

        /// <summary>أمر الملحق، لكل من يرى الملحق (وقد يكون موقّعاً لا يملك عرض الأوامر): رأسه مختصر بلا تواقيع ولا تنبيهات</summary>
        public async Task<SupervisionContractChangeDto> SourceAsync(SupervisionDocument order, Viewer viewer)
        {
            var dto = await RowAsync(order.Id);
            dto.Document = await _documents.SummaryAsync(order.Id, viewer);
            await FillAsync(dto, order, viewer);
            return dto;
        }

        private async Task<SupervisionContractChangeDto> RowAsync(int id) =>
            (await _service.GetDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.ChangeOrder);

        private async Task FillAsync(SupervisionContractChangeDto dto, SupervisionDocument document, Viewer viewer)
        {
            var contract = await _meter.MeasureAsync(document);
            await FillAsync(dto, document.Change!, contract, viewer);
            Complete(dto, viewer);
        }

        public async Task<SupervisionChangePreviewDto> PreviewAsync(SupervisionDocument document, Viewer viewer)
        {
            var (change, contract) = (document.Change!, document.Contract!);
            var dto = new SupervisionChangePreviewDto { Problem = SupervisionChangeRules.LimitProblem(change, contract) };
            await FillAsync(dto, change, contract, viewer);
            dto.Warnings = await EffectWarningsAsync(dto, change, contract);
            return dto;
        }

        // ════════════════════ التنبيهات ════════════════════

        private async Task<List<string>> WarningsAsync(SupervisionContractChangeDto dto, SupervisionDocument document)
        {
            if (document.Status == SupervisionDocumentStatus.Archived)
                return dto.NeedsJustification && dto.Annex?.Status != (int)SupervisionDocumentStatus.Archived
                    ? [dto.Annex == null ? "لم يصدر ملحق العقد عن هذا الأمر بعد" : $"ملحق العقد {dto.Annex.Number} {dto.Annex.StatusName} — لم يُعتمد بعد"] : [];
            var warnings = await EffectWarningsAsync(dto, document.Change!, document.Contract!);
            // أمر ينتظر التواقيع وتغيّر عقده بعد إرساله: يُعرف قبل التوقيع الأخير
            if (document.Status == SupervisionDocumentStatus.PendingSignatures && await _meter.ProblemAsync(document) is string problem)
                warnings.Insert(0, $"لا يُعتمد كما هو الآن: {problem}");
            return warnings;
        }

        /// <summary>ما يُنبَّه إليه في أرقام أمر لم يُعتمد</summary>
        private async Task<List<string>> EffectWarningsAsync(SupervisionChangeCalculationDto dto, SupervisionContractChange change, SupervisionContract contract)
        {
            List<string> warnings = [];
            if (dto.Limit.IsOver && change.ExceptionalDecision != null) warnings.Add($"يتجاوز حد أوامر التغيير بقرار استثنائي: {change.ExceptionalDecision}");
            if (dto.Limit.IsNear && SupervisionChangeRules.ChangesValue(change))
                warnings.Add($"اقتربت أوامر التغيير من حدها ({SupervisionChanges.Number(dto.Limit.LimitPercent)}%): بلغت {SupervisionChanges.Number(Math.Max(dto.Limit.IncreasePercent, dto.Limit.DecreasePercent))}%");
            if (change.Lines.Any(l => !l.IsNew && l.QuantityChange < 0))
            {
                var measured = SupervisionQuantityRules.Totals(await _quantities.GetMeasuredAsync(contract.Id));
                Add("بنود تنزل كميتها عن المنفَّذ منها", change.Lines.Where(l => !l.IsNew && l.QuantityChange < 0
                    && measured.GetValueOrDefault(l.ContractItemId!.Value) > l.QuantityBefore + l.QuantityChange).Select(l => l.ContractItem!.Code));
            }
            var codes = contract.Items.Select(i => i.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Add("بنود جديدة كودها موجود في العقد — هل المقصود زيادة كميتها؟", change.Lines.Where(l => l.IsNew && l.ContractItemId == null && codes.Contains(l.Code!)).Select(l => l.Code!));
            return warnings;

            void Add(string title, IEnumerable<string> items)
            {
                const int shown = 5;
                var list = items.ToList();
                if (list.Count > 0) warnings.Add($"{title}: {string.Join("، ", list.Take(shown))}{(list.Count > shown ? $" و{list.Count - shown} غيرها" : string.Empty)}");
            }
        }
    }
}
