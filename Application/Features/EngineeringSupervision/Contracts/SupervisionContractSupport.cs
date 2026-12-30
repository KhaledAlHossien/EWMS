using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Boqs;
using Application.Features.EngineeringSupervision.Changes;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.FollowUp;
using Application.Features.EngineeringSupervision.Quantities;
using Application.Features.EngineeringSupervision.Warnings;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Contracts
{
    /// <summary>
    /// ما تتشاركه عمليات العقود: التحميل بالحدّ، تطبيق النموذج وبنوده، حفظ إجراء بسجله، والـ DTO بأعلامه وتنبيهاته.
    /// </summary>
    public class SupervisionContractSupport
    {
        public const string RateForDollarOnly = "العقد بالليرة السورية — سعر الصرف لعقد بالدولار";

        private readonly ISupervisionContractService _service;
        private readonly ISupervisionBoqService _boqs;
        private readonly ISupervisionContractorService _contractors;
        private readonly ISupervisionQuantityService _quantities;
        private readonly ISupervisionChangeService _changes;
        private readonly ISupervisionWarningService _letters;
        private readonly SupervisionFollowUpSupport _followUp;
        private readonly SupervisionKit _kit;

        public SupervisionContractSupport(ISupervisionContractService service, ISupervisionBoqService boqs, ISupervisionContractorService contractors,
            ISupervisionQuantityService quantities, ISupervisionChangeService changes, ISupervisionWarningService letters,
            SupervisionFollowUpSupport followUp, SupervisionKit kit)
        {
            _service = service;
            _boqs = boqs;
            _contractors = contractors;
            _quantities = quantities;
            _changes = changes;
            _letters = letters;
            _followUp = followUp;
            _kit = kit;
        }

        public async Task<SupervisionContract> LoadAsync(int id, Viewer viewer, bool withItems = false)
        {
            var contract = await _service.GetByIdAsync(id, withItems) ?? throw new KeyNotFoundException("العقد غير موجود");
            SupervisionRules.EnsureInScope(viewer, contract.Project.BranchId);
            return contract;
        }

        /// <summary>عقد يُعمل عليه: ضمن الحدّ ومشروعه مفتوح</summary>
        public async Task<SupervisionContract> LoadOpenAsync(int id, Viewer viewer, bool withItems = false)
        {
            var contract = await LoadAsync(id, viewer, withItems);
            SupervisionRules.EnsureOpen(contract.Project);
            return contract;
        }

        public static void EnsureEditable(SupervisionContract contract)
        {
            if (SupervisionRules.IsEditable(contract.Status)) return;
            throw new InvalidOperationException(SupervisionRules.CanReturnToPreparation(contract.Status)
                ? $"العقد {SupervisionRules.Name(contract.Status)} — أعده إلى الإعداد بسبب لتعديله"
                : $"العقد {SupervisionRules.Name(contract.Status)} — لا يُعدَّل");
        }

        // ════════════════════ النموذج ════════════════════

        public async Task<int> EligibleContractorAsync(int id)
        {
            var contractor = await _contractors.GetByIdAsync(id) ?? throw new KeyNotFoundException("المقاول غير موجود في السجل");
            SupervisionRules.EnsureEligible(contractor, DateTime.Today);
            return contractor.Id;
        }

        public async Task EnsureNumberFreeAsync(string? number, int contractId)
        {
            if (number != null && await _service.NumberExistsAsync(number, contractId))
                throw new InvalidOperationException($"رقم العقد «{number}» مستخدم في عقد آخر");
        }

        /// <summary>بيانات العقد وبنوده وقيمته (المقاول والشروط يطبقهما المعالج)</summary>
        public async Task ApplyAsync(SupervisionContractFormDto dto, SupervisionContract contract)
        {
            var number = SupervisionRules.Clean(dto.Number);
            await EnsureNumberFreeAsync(number, contract.Id);
            contract.Number = number;
            contract.Title = dto.Title.Trim();
            contract.Scope = SupervisionRules.Clean(dto.Scope);
            contract.Currency = (SupervisionCurrency)dto.Currency;
            contract.UsdToSypRate = dto.UsdToSypRate;
            contract.DurationDays = dto.DurationDays;
            contract.PaymentTerms = SupervisionRules.Clean(dto.PaymentTerms);
            await ApplyItemsAsync(contract, dto.Items ?? []);
            contract.Value = dto.Value ?? ItemsTotal(contract);
        }

        /// <summary>
        /// بنود النموذج بترتيبها: يُعدَّل الموجود (Id) في مكانه، ويُضاف الجديد، ويُحذف ما غاب. بند تغيّر ربطه بجدول الكميات
        /// يُستبدل ببند جديد، فلا يمر الحفظ بحالة وسطى فيها البند نفسه مرتين (الفهرس الفريد يرفضها).
        /// </summary>
        public async Task ApplyItemsAsync(SupervisionContract contract, IReadOnlyList<SupervisionContractItemFormDto> items)
        {
            var linkedIds = items.Where(i => i.BoqItemId is > 0).Select(i => i.BoqItemId!.Value).Distinct().ToList();
            var boqItems = linkedIds.Count == 0 ? [] : (await _boqs.GetItemsAsync(linkedIds)).ToDictionary(i => i.Id);
            var existing = contract.Items.ToDictionary(i => i.Id);
            HashSet<int> linked = [], seen = [], kept = [];
            List<SupervisionContractItem> added = [];
            for (var n = 0; n < items.Count; n++)
            {
                var (form, place) = (items[n], $"البند {n + 1}");
                SupervisionBoqItem? boqItem = null;
                if (form.BoqItemId is int boqItemId and > 0)
                {
                    boqItem = boqItems.GetValueOrDefault(boqItemId);
                    if (boqItem == null || boqItem.Boq.ProjectId != contract.ProjectId)
                        throw new KeyNotFoundException($"{place}: غير موجود في جدول كميات هذا المشروع");
                    if (!linked.Add(boqItem.Id))
                        throw new InvalidOperationException($"{place}: «{boqItem.Code}» مكرر — بند جدول الكميات يُدرج مرة واحدة في العقد");
                }

                SupervisionContractItem? item = null;
                if (form.Id is int itemId and > 0)
                {
                    if (!existing.TryGetValue(itemId, out item) || !seen.Add(itemId))
                        throw new KeyNotFoundException($"{place}: غير موجود في هذا العقد — أعد تحميل الصفحة ثم أعد المحاولة");
                    if (item.BoqItemId == boqItem?.Id) kept.Add(itemId);
                    else item = null;
                }
                if (item == null)
                {
                    if (boqItem is { Boq.IsCurrent: false })
                        throw new InvalidOperationException($"{place}: «{boqItem.Code}» من النسخة V{boqItem.Boq.VersionNumber} — اختره من النسخة المعمول بها من جدول الكميات");
                    item = new SupervisionContractItem { BoqItemId = boqItem?.Id };
                    added.Add(item);
                }
                item.SortOrder = n + 1;
                item.Code = boqItem?.Code ?? form.Code!.Trim();
                item.Description = boqItem?.Description ?? form.Description!.Trim();
                item.Unit = boqItem?.Unit ?? form.Unit!.Trim();
                item.Quantity = form.Quantity;
                item.UnitPrice = form.UnitPrice;
            }
            await EnsureItemsUnusedAsync(contract, contract.Items.Where(i => !kept.Contains(i.Id)).ToList());
            contract.Items.RemoveAll(i => !kept.Contains(i.Id));
            contract.Items.AddRange(added);
        }

        /// <summary>عقد أُعيد إلى الإعداد وله وثائق تذكر بنوده: المذكور منها لا يُحذف ولا يُغيَّر ربطه بجدول الكميات</summary>
        private async Task EnsureItemsUnusedAsync(SupervisionContract contract, IReadOnlyCollection<SupervisionContractItem> removed)
        {
            if (contract.Id == 0 || removed.Count == 0) return;
            var usedIds = await _service.GetUsedItemIdsAsync(contract.Id);
            var used = removed.Where(i => usedIds.Contains(i.Id)).Select(i => i.Code).ToList();
            if (used.Count > 0)
                throw new InvalidOperationException($"بنود مذكورة في وثائق العقد (زيارات أو محاضر حصر أو مطابقات أو أوامر تغيير): {string.Join("، ", used.Take(5))}{(used.Count > 5 ? $" و{used.Count - 5} غيرها" : string.Empty)} — لا تُحذف من العقد ولا يُغيَّر ربطها بجدول الكميات");
        }

        /// <summary>مجموع بنود العقد، ولا يتجاوز ما يتسع له حقل القيمة</summary>
        public static decimal ItemsTotal(SupervisionContract contract)
        {
            var total = contract.Items.Sum(i => SupervisionRules.LineTotal(i.Quantity, i.UnitPrice));
            return total <= SupervisionItemRules.MaxAmount
                ? total
                : throw new InvalidOperationException("مجموع بنود العقد أكبر من الحد المسموح — راجع الكميات والأسعار");
        }

        /// <summary>
        /// بند بسعر صفر لا يُوقَّع: لا يدخل في نسبة الإنجاز ولا في قيمة المنفَّذ ولا في مطابقة الكشوف. (عقد بقيمة إجمالية بلا بنود مسموح.)
        /// </summary>
        public static string? UnpricedProblem(int count) =>
            count == 0 ? null : $"بنود بلا سعر: {count} — اكتب أسعارها قبل التوقيع، أو احذفها إن كان العقد بقيمة إجمالية";

        // ════════════════════ الحفظ مع السجل ════════════════════

        /// <summary>إجراء على العقد (توقيع، تصديق، إعادة، إلغاء، فسخ): يحفظ ويسجّل ويعيد التفاصيل</summary>
        public async Task<SupervisionContractDto> SaveActionAsync(SupervisionContract contract, byte[]? rowVersion, Viewer viewer,
            SupervisionLogAction action, string title, string? details)
        {
            contract.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(contract, rowVersion);
            await _kit.LogAsync(contract.Project, SupervisionEntityType.Contract, contract.Id, action, title, details);
            return await DetailAsync(contract.Id, viewer);
        }

        /// <summary>«رقم 15 — تمديدات كهربائية» أو الموضوع وحده قبل ترقيمه</summary>
        public static string Label(SupervisionContract contract) =>
            contract.Number is string number ? $"رقم {number} — {contract.Title}" : $"«{contract.Title}»";

        // ════════════════════ الـ DTO ════════════════════

        /// <summary>الأسماء والمحسوبات والأعلام (القائمة والتفاصيل)</summary>
        public static SupervisionContractDto Complete(SupervisionContractDto dto, Viewer viewer)
        {
            var status = (SupervisionContractStatus)dto.Status;
            dto.StatusName = SupervisionRules.Name(status);
            dto.CurrencyName = SupervisionRules.Name((SupervisionCurrency)dto.Currency);
            dto.PlannedEndDate = SupervisionRules.PlannedEnd(dto.CommencementDate, dto.CurrentDurationDays);
            dto.OriginalEndDate = SupervisionRules.PlannedEnd(dto.CommencementDate, dto.DurationDays);
            dto.ChangeLimit = SupervisionChangeRules.Limit(dto.Value, dto.Terms.ChangeLimitPercent, dto.ChangeLimit.Increases, dto.ChangeLimit.Decreases);
            dto.FinalGuaranteeRequired = dto.FinalGuaranteeExempt ? 0 : SupervisionRules.RequiredGuarantee(dto.CurrentValue, dto.Terms.FinalGuaranteePercent);

            var open = SupervisionRules.IsOpen((SupervisionProjectStatus)dto.ProjectStatus);
            bool Can(string permission) => open && SupervisionRules.Can(viewer, permission, dto.BranchId);
            var editable = SupervisionRules.IsEditable(status);
            dto.CanEdit = editable && Can(SupervisionPermissions.EditContract);
            dto.CanAttach = Can(SupervisionPermissions.EditContract);
            dto.CanDelete = editable && dto.GuaranteesCount == 0 && dto.AttachmentsCount == 0 && dto.DocumentsCount == 0 && Can(SupervisionPermissions.DeleteContract);
            dto.CanSign = editable && Can(SupervisionPermissions.SignContract);
            dto.CanCertify = status == SupervisionContractStatus.AwaitingCertification && Can(SupervisionPermissions.SignContract);
            dto.CanReturnToPreparation = SupervisionRules.CanReturnToPreparation(status) && Can(SupervisionPermissions.SignContract);
            dto.CanCancel = SupervisionRules.CanCancel(status) && Can(SupervisionPermissions.CloseContract);
            dto.CanTerminate = SupervisionRules.CanTerminate(status) && Can(SupervisionPermissions.CloseContract);
            dto.CanAddGuarantee = !SupervisionRules.IsClosed(status) && Can(SupervisionPermissions.CreateGuarantee);
            dto.CanSetExchangeRate = SupervisionRules.TakesExchangeRate((SupervisionCurrency)dto.Currency, status) && Can(SupervisionPermissions.EditContract);

            bool CanAdd(SupervisionDocumentKind kind) => Can(SupervisionDocumentRules.PermissionsOf(kind).Create)
                && SupervisionDocumentRules.CreateProblem(kind, status, dto.CommencementDate, dto.ActualEndDate) == null;
            dto.AddableDocumentKinds = SupervisionDocumentRules.GeneralContractKinds.Where(CanAdd).Select(k => (int)k).ToList();
            dto.CanAddDocument = dto.AddableDocumentKinds.Count > 0;
            dto.CanAddVisit = CanAdd(SupervisionDocumentKind.FieldVisit);
            dto.CanAddQuantityReport = CanAdd(SupervisionDocumentKind.QuantityReport);
            dto.CanAddMaterialReport = CanAdd(SupervisionDocumentKind.MaterialReport);
            dto.CanAddChange = CanAdd(SupervisionDocumentKind.ChangeOrder);
            dto.CanAddWarning = CanAdd(SupervisionDocumentKind.ContractorWarning);
            return dto;
        }

        /// <summary>العقد ببنوده، وما أخذته منها عقود المشروع الأخرى، ومتابعة تنفيذه، وتنبيهاته</summary>
        public async Task<SupervisionContractDto> DetailAsync(int id, Viewer viewer)
        {
            var dto = Complete(await _service.GetDtoAsync(id) ?? throw new KeyNotFoundException("العقد غير موجود"), viewer);
            dto.Items = await _service.GetItemsAsync(id);
            foreach (var item in dto.Items) item.Total = SupervisionRules.LineTotal(item.CurrentQuantity, item.UnitPrice);
            await AddOtherContractsAsync(dto);
            await _followUp.AddAsync([dto], viewer, DateTime.Now);
            dto.Warnings = await WarningsAsync(dto);
            if (dto.CanAddWarning)
                dto.SuggestedWarnings = SupervisionWarningRules.Suggest(dto, await _letters.GetExpiredGuaranteesAsync(id, DateTime.Today), await _letters.GetForContractAsync(id), DateTime.Today);
            return dto;
        }

        private async Task AddOtherContractsAsync(SupervisionContractDto dto)
        {
            var boqIds = dto.Items.Where(i => i.BoqId != null).Select(i => i.BoqId!.Value).Distinct().ToList();
            if (boqIds.Count == 0) return;
            var rows = await _service.GetContractedAsync(dto.ProjectId);
            var codes = (await _boqs.GetItemCodesAsync(boqIds)).ToLookup(c => c.BoqId);
            foreach (var boqId in boqIds)
            {
                var others = SupervisionBoqRules.Contracted(boqId, codes[boqId].Select(c => (c.ItemId, c.Code)).ToList(), rows, exceptContractId: dto.Id);
                foreach (var item in dto.Items.Where(i => i.BoqId == boqId)) item.OtherContractsQuantity = others.GetValueOrDefault(item.BoqItemId!.Value);
            }
        }

        private async Task<List<string>> WarningsAsync(SupervisionContractDto dto)
        {
            List<string> warnings = [];
            var status = (SupervisionContractStatus)dto.Status;
            // المستلم نهائياً أيضاً: يبقى في متوسط إنجاز المشروع
            if (dto.UsdToSypRate == null && SupervisionDocumentRules.IsSigned(status) && SupervisionRules.IsOpen((SupervisionProjectStatus)dto.ProjectStatus)
                && SupervisionRules.TakesExchangeRate((SupervisionCurrency)dto.Currency, status) && await _service.HasSignedSypAsync(dto.ProjectId))
                warnings.Add("العقد بالدولار بلا سعر صرف، وفي المشروع عقد بالليرة: لا يُحسب إنجاز المشروع قبل كتابته");
            if (SupervisionRules.IsClosed(status)) return warnings;

            if (await _contractors.GetByIdAsync(dto.ContractorId) is { } contractor)
            {
                if (!SupervisionRules.IsEligible(contractor.Status, contractor.StatusUntil, DateTime.Today))
                    warnings.Add($"المقاول {SupervisionRules.Name(contractor.Status)}: {contractor.StatusReason}");
                warnings.AddRange(SupervisionRules.ContractorWarnings(contractor.CommercialRegisterExpiry, contractor.UnionMembershipExpiry, DateTime.Today)
                    .Select(w => $"المقاول: {w}"));
            }
            if (dto.ItemsTotal is decimal total && total != dto.CurrentValue)
                warnings.Add($"قيمة العقد ({SupervisionChanges.Number(dto.CurrentValue)}) لا تساوي مجموع بنوده ({SupervisionChanges.Number(total)})");
            if (SupervisionRules.IsEditable(status) && UnpricedProblem(dto.Items.Count(i => i.UnitPrice == 0)) is string unpriced) warnings.Add(unpriced);
            var over = dto.Items.Count(i => i.BoqQuantity is decimal limit && i.CurrentQuantity + (i.OtherContractsQuantity ?? 0) > limit);
            if (over > 0) warnings.Add($"بنود كميتها مع عقود المشروع الأخرى أكبر من كمية جدول الكميات: {over}");
            if (SupervisionRules.IsEditable(status) && (await _boqs.GetForProjectAsync(dto.ProjectId)).FirstOrDefault(b => b.IsCurrent) is { } current
                && dto.Items.Any(i => i.BoqId != null && i.BoqId != current.Id))
                warnings.Add($"بنود مربوطة بنسخة سابقة من جدول الكميات، والمعمول بها V{current.VersionNumber}");
            if (SupervisionRules.NeedsFinalGuarantee(status) && dto.FinalGuaranteeHeld < dto.FinalGuaranteeRequired)
                warnings.Add($"التأمين النهائي المحجوز ({SupervisionChanges.Number(dto.FinalGuaranteeHeld)}) أقل من المطلوب ({SupervisionChanges.Number(dto.FinalGuaranteeRequired)} {dto.CurrencyName})");
            await AddChangeWarningsAsync(dto, warnings);
            await AddFollowUpWarningsAsync(dto, status, warnings);
            return warnings;
        }

        private async Task AddChangeWarningsAsync(SupervisionContractDto dto, List<string> warnings)
        {
            var limit = dto.ChangeLimit;
            if (SupervisionChangeRules.LimitNotice(limit) is string notice) warnings.Add(notice);
            if (dto.ChangesValue == 0 && dto.ExtensionDays == 0 && limit.Increases == 0 && limit.Decreases == 0) return;
            var without = await _changes.GetWithoutAnnexAsync(dto.Id);
            if (without.Count > 0) warnings.Add($"أوامر تغيير معتمدة لم يُعتمد ملحق العقد عنها: {string.Join("، ", without)}");
        }

        private async Task AddFollowUpWarningsAsync(SupervisionContractDto dto, SupervisionContractStatus status, List<string> warnings)
        {
            var followUp = dto.FollowUp;
            if (followUp.DelayDays > 0)
            {
                warnings.Add(status == SupervisionContractStatus.Running
                    ? $"انتهت مدة العقد منذ {SupervisionRules.DaysText(followUp.DelayDays)} (الإنجاز التعاقدي {dto.PlannedEndDate:yyyy/MM/dd}) وأعماله جارية"
                    : $"تأخر انتهاء الأعمال {SupervisionRules.DaysText(followUp.DelayDays)} عن الإنجاز التعاقدي ({dto.PlannedEndDate:yyyy/MM/dd})");
                if (dto.Terms.MaxDelayDays is int limit && followUp.DelayDays > limit)
                    warnings.Add($"التأخير أكبر من الحد المتفق عليه في العقد ({SupervisionRules.DaysText(limit)})");
            }
            if (status == SupervisionContractStatus.Running && dto.CommencementDate is DateTime commencement
                && DateTime.Today > SupervisionContractStepRules.StartDeadline(commencement, await _kit.SettingsAsync(dto.BranchId)) && !await _service.HasStartedAsync(dto.Id))
                warnings.Add(SupervisionContractStepRules.StartProblem(commencement));
            if (followUp.ExecutedValue > dto.CurrentValue)
                warnings.Add($"قيمة المنفَّذ ({SupervisionChanges.Number(followUp.ExecutedValue)}) أكبر من قيمة العقد ({SupervisionChanges.Number(dto.CurrentValue)} {dto.CurrencyName})");
            if (followUp.MeasuredPercent != null)
            {
                var executed = SupervisionQuantityRules.Totals(await _quantities.GetMeasuredAsync(dto.Id));
                var overrun = dto.Items.Count(i => executed.GetValueOrDefault(i.Id) > i.CurrentQuantity);
                if (overrun > 0) warnings.Add($"بنود تجاوز المنفَّذ منها كمية العقد: {overrun}");
            }
            if (followUp.OverdueFindings > 0) warnings.Add($"ملاحظات ميدانية فات موعد معالجتها: {followUp.OverdueFindings}");
            if (status == SupervisionContractStatus.ProvisionallyAccepted && dto.WarrantyEnd is DateTime end && end.Date < DateTime.Today)
                warnings.Add($"انتهت مدة الضمان منذ {SupervisionRules.DaysText((DateTime.Today - end.Date).Days)} ({end:yyyy/MM/dd}) ولم يُسجَّل الاستلام النهائي");
        }
    }
}
