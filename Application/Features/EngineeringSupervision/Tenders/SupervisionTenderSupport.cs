using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Bids;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>
    /// ما تتشاركه عمليات التعاقد: التحميل بالحدّ، تطبيق نموذج الطلب، حفظ خطوة بسجلها، والـ DTO بأعلامه وتنبيهاته. رمز تزامن العملية
    /// (UpdatedAt) يتغير مع كل عرض ومحضر، فخطوتان متعارضتان في اللحظة نفسها لا تمران معاً.
    /// </summary>
    public class SupervisionTenderSupport
    {
        private readonly ISupervisionTenderService _service;
        private readonly ISupervisionNumberService _numbers;
        private readonly ISupervisionBoqService _boqs;
        private readonly SupervisionBidSupport _bids;
        private readonly SupervisionKit _kit;

        public SupervisionTenderSupport(ISupervisionTenderService service, ISupervisionNumberService numbers, ISupervisionBoqService boqs, SupervisionBidSupport bids,
            SupervisionKit kit)
        {
            _service = service;
            _numbers = numbers;
            _boqs = boqs;
            _bids = bids;
            _kit = kit;
        }

        // ════════════════════ التحميل ════════════════════

        public async Task<SupervisionTender> LoadAsync(int id, Viewer viewer)
        {
            var tender = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("عملية التعاقد غير موجودة");
            SupervisionRules.EnsureInScope(viewer, tender.Project.BranchId);
            return tender;
        }

        /// <summary>عملية يُعمل عليها: ضمن الحدّ ومشروعها مفتوح</summary>
        public async Task<SupervisionTender> LoadOpenAsync(int id, Viewer viewer)
        {
            var tender = await LoadAsync(id, viewer);
            SupervisionRules.EnsureOpen(tender.Project);
            return tender;
        }

        public Task<SupervisionBid> LoadBidAsync(int id, Viewer viewer) => _bids.LoadAsync(id, viewer);

        /// <summary>
        /// عملية يُضاف إليها كتاب ترسية أو إخطار بها: مشروعها مفتوح، وحان وقته، ولا مثيل له قيد الإعداد. رمز تزامن العملية (يُحفظ
        /// مع الوثيقة) يحرس ذلك من إضافتين في اللحظة نفسها.
        /// </summary>
        public async Task<SupervisionTender> TenderForAsync(SupervisionDocumentKind kind, int tenderId, Viewer viewer)
        {
            var tender = await LoadOpenAsync(tenderId, viewer);
            var facts = new SupervisionTenderFacts(tender.Path, tender.Status, null, tender.Bids.Any(b => b.Price != null), null, null, tender.AwardDeadline);
            if (SupervisionTenderDocumentRules.StageProblem(kind, facts) is string problem) throw new InvalidOperationException(problem);
            if ((await _service.GetPapersAsync(tender.Id)).FirstOrDefault(p => p.Kind == (int)kind && p.Status != (int)SupervisionDocumentStatus.Archived) is { } other)
                throw new InvalidOperationException($"للعملية {SupervisionRules.Name(kind)} لم يُؤرشف: {other.Number} ({SupervisionRules.Name((SupervisionDocumentStatus)other.Status)}) — عدّله بدل كتابة ثانٍ");
            tender.UpdatedAt = DateTime.Now;
            return tender;
        }

        /// <summary>
        /// محضر أو كتاب ترسية بانتظار التواقيع يصف العروض كما هي الآن: لا يتغير فيها شيء ولا تُغلق العملية قبل أن يُعتمد أو يُسحب
        /// </summary>
        public async Task EnsureNothingInSigningAsync(int tenderId)
        {
            if ((await _service.GetPapersAsync(tenderId)).FirstOrDefault(p => p.Status == (int)SupervisionDocumentStatus.PendingSignatures) is { } paper)
                throw new InvalidOperationException($"{SupervisionRules.Name((SupervisionDocumentKind)paper.Kind)} {paper.Number} بانتظار التواقيع — اسحبه إلى مسودة أولاً");
        }

        public async Task EnsureNoContractAsync(int tenderId, string action)
        {
            if (await _service.GetContractAsync(tenderId) is { } contract)
                throw new InvalidOperationException($"أُنشئ منها عقد {(contract.Number is string number ? $"رقم {number} " : string.Empty)}({SupervisionRules.Name(contract.Status)}) — ألغه أو احذفه قبل {action}");
        }

        // ════════════════════ الإضافة ونموذج الطلب ════════════════════

        /// <summary>مسودة بلا رقم؛ الرقم يُؤخذ عند الإضافة كي لا يضيع مع نموذج مرفوض</summary>
        public static SupervisionTender New(SupervisionProject project, Viewer viewer) => new()
        {
            ProjectId = project.Id,
            Project = project,
            Status = SupervisionTenderStatus.Draft,
            Attempt = 1,
            CreatedByUserId = viewer.Id,
            CreatedAt = DateTime.Now
        };

        /// <summary>
        /// إعادة طرح: بيانات الطلب ومعاييره وبنوده. السعر السري يُحدَّد من جديد، وبند من نسخة سابقة من جدول الكميات يسقط
        /// </summary>
        public static SupervisionTender CopyOf(SupervisionTender previous, Viewer viewer)
        {
            var tender = New(previous.Project, viewer);
            (tender.PreviousTenderId, tender.Attempt) = (previous.Id, previous.Attempt + 1);
            (tender.Title, tender.Path, tender.RequestingParty, tender.Justification) = (previous.Title, previous.Path, previous.RequestingParty, previous.Justification);
            (tender.Scope, tender.InquiryContact) = (previous.Scope, previous.InquiryContact);
            (tender.BudgetLine, tender.ReservationNumber, tender.ReservedAmount) = (previous.BudgetLine, previous.ReservationNumber, previous.ReservedAmount);
            (tender.Currency, tender.EstimatedValue, tender.MaxDurationDays) = (previous.Currency, previous.EstimatedValue, previous.MaxDurationDays);
            (tender.InitialGuaranteeAmount, tender.OfferValidityDays, tender.PaymentTerms) = (previous.InitialGuaranteeAmount, previous.OfferValidityDays, previous.PaymentTerms);
            (tender.DocsPassScore, tender.TechnicalPassScore, tender.TechnicalWeightPercent) = (previous.DocsPassScore, previous.TechnicalPassScore, previous.TechnicalWeightPercent);
            SupervisionRules.CopyTerms(previous, tender);
            tender.Criteria = previous.Criteria.Select(c => new SupervisionTenderCriterion
            {
                Phase = c.Phase,
                Title = c.Title,
                MaxScore = c.MaxScore,
                IsMandatory = c.IsMandatory,
                SortOrder = c.SortOrder
            }).ToList();
            tender.Items = previous.Items.Where(i => i.BoqItem.Boq.IsCurrent).Select(i => new SupervisionTenderItem { BoqItemId = i.BoqItemId, Quantity = i.Quantity }).ToList();
            return tender;
        }

        public async Task AddAsync(SupervisionTender tender)
        {
            var year = tender.CreatedAt.Year;
            tender.Number = SupervisionTenderRules.Number(year, await _numbers.NextTenderAsync(year));
            await _service.AddAsync(tender);
        }

        public async Task ApplyAsync(SupervisionTenderFormDto dto, SupervisionTender tender, Viewer viewer)
        {
            var settings = await _kit.SettingsAsync(tender.Project.BranchId);
            var isNew = tender.Id == 0;
            var path = (SupervisionTenderPath)dto.Path;
            var pathChanged = isNew || path != tender.Path;
            tender.Path = path;
            tender.Title = dto.Title.Trim();
            tender.Scope = SupervisionRules.Clean(dto.Scope);
            tender.RequestingParty = dto.RequestingParty.Trim();
            tender.Justification = SupervisionRules.Clean(dto.Justification);
            tender.BudgetLine = SupervisionRules.Clean(dto.BudgetLine);
            tender.ReservationNumber = SupervisionRules.Clean(dto.ReservationNumber);
            tender.ReservedAmount = dto.ReservedAmount;
            tender.Currency = (SupervisionCurrency)dto.Currency;
            // من لا يرى الكلفة التقديرية لا يعرف ما يمسحه بنموذجه، فتبقى كما هي
            if (viewer.Has(SupervisionPermissions.ViewEstimatedPrices)) tender.EstimatedValue = dto.EstimatedValue;
            tender.MaxDurationDays = dto.MaxDurationDays;
            tender.InitialGuaranteeAmount = dto.InitialGuaranteeAmount;
            tender.OfferValidityDays = dto.OfferValidityDays ?? (isNew ? settings.OfferValidityDays : tender.OfferValidityDays);
            if (dto.Terms != null) SupervisionRules.CopyTerms(dto.Terms, tender);
            else if (isNew) SupervisionRules.CopyTerms(settings, tender);
            tender.PaymentTerms = SupervisionRules.Clean(dto.PaymentTerms);
            tender.InquiryContact = SupervisionRules.Clean(dto.InquiryContact);

            tender.DocsPassScore = SupervisionTenderRules.HasDocuments(path) ? dto.DocsPassScore ?? (pathChanged ? settings.DocsPassScore : tender.DocsPassScore) : 0;
            tender.TechnicalPassScore = SupervisionTenderRules.HasTechnical(path) ? dto.TechnicalPassScore ?? tender.TechnicalPassScore ?? settings.TechnicalPassScore : null;
            tender.TechnicalWeightPercent = SupervisionTenderRules.HasTechnical(path)
                ? dto.TechnicalWeightPercent ?? tender.TechnicalWeightPercent ?? settings.TechnicalWeightPercent : null;
            ApplyCriteria(dto.Criteria, tender, pathChanged);
            if (dto.Items != null) await ApplyItemsAsync(dto.Items, tender);
        }

        /// <summary>معايير النموذج بترتيبها تحل محل ما قبلها؛ وبلا معايير: بطاقتهم عند الإضافة أو تغيير المسار</summary>
        private static void ApplyCriteria(List<SupervisionTenderCriterionFormDto>? forms, SupervisionTender tender, bool pathChanged)
        {
            if (forms == null)
            {
                if (!pathChanged) return;
                var kept = tender.Criteria.Where(c => SupervisionTenderRules.HasPhase(tender.Path, c.Phase)).Select(c => c.Phase).ToHashSet();
                tender.Criteria.RemoveAll(c => !SupervisionTenderRules.HasPhase(tender.Path, c.Phase));
                tender.Criteria.AddRange(SupervisionTenderRules.DefaultCriteria(tender.Path).Where(c => !kept.Contains(c.Phase)));
                return;
            }
            foreach (var phase in forms.Select(f => (SupervisionTenderPhase)f.Phase).Distinct())
                if (!SupervisionTenderRules.HasPhase(tender.Path, phase))
                    throw new InvalidOperationException($"مسار «{SupervisionRules.Name(tender.Path)}» بلا معايير لمرحلة {SupervisionRules.Name(phase)}");
            tender.Criteria.Clear();
            foreach (var group in forms.GroupBy(f => f.Phase))
                tender.Criteria.AddRange(group.Select((f, i) => new SupervisionTenderCriterion
                {
                    Phase = (SupervisionTenderPhase)f.Phase,
                    Title = f.Title.Trim(),
                    MaxScore = f.MaxScore,
                    IsMandatory = f.IsMandatory,
                    SortOrder = i + 1
                }));
        }

        /// <summary>بنود النموذج: كلها من جدول كميات المشروع، والجديد منها من النسخة المعمول بها، وكميته لا تزيد عن كمية الجدول</summary>
        private async Task ApplyItemsAsync(List<SupervisionTenderItemFormDto> forms, SupervisionTender tender)
        {
            var ids = forms.Select(f => f.BoqItemId).ToList();
            if (ids.Distinct().Count() != ids.Count) throw new InvalidOperationException("بند مكرر — يُطرح البند مرة واحدة في العملية");
            var boqItems = ids.Count == 0 ? [] : (await _boqs.GetItemsAsync(ids)).ToDictionary(i => i.Id);
            var existing = tender.Items.ToDictionary(i => i.BoqItemId);
            for (var n = 0; n < forms.Count; n++)
            {
                var (form, place) = (forms[n], $"البند {n + 1}");
                if (!boqItems.TryGetValue(form.BoqItemId, out var source) || source.Boq.ProjectId != tender.ProjectId)
                    throw new KeyNotFoundException($"{place}: غير موجود في جدول كميات هذا المشروع");
                if (form.Quantity > source.Quantity)
                    throw new InvalidOperationException($"{place}: كمية «{source.Code}» المطروحة أكبر من كمية جدول الكميات ({SupervisionChanges.Number(source.Quantity)})");
                if (existing.TryGetValue(source.Id, out var item)) item.Quantity = form.Quantity;
                else if (source.Boq.IsCurrent) tender.Items.Add(new SupervisionTenderItem { BoqItemId = source.Id, Quantity = form.Quantity });
                else throw new InvalidOperationException($"{place}: «{source.Code}» من النسخة V{source.Boq.VersionNumber} — اختره من النسخة المعمول بها من جدول الكميات");
            }
            tender.Items.RemoveAll(i => !ids.Contains(i.BoqItemId));
        }

        // ════════════════════ الحفظ مع السجل ════════════════════

        /// <summary>خطوة في العملية: تُحفظ وتُسجَّل وتُعاد تفاصيلها</summary>
        public async Task<SupervisionTenderDto> SaveAsync(SupervisionTender tender, byte[]? rowVersion, Viewer viewer, SupervisionLogAction action, string verb, string? details = null)
        {
            tender.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(tender, rowVersion);
            await LogAsync(tender, action, verb, details);
            return await DetailAsync(tender.Id, viewer);
        }

        public Task LogAsync(SupervisionTender tender, SupervisionLogAction action, string verb, string? details = null) =>
            _kit.LogAsync(tender.Project, SupervisionEntityType.Tender, tender.Id, action, $"{verb} عملية التعاقد {SupervisionTenderRules.Label(tender)}", details);

        // ════════════════════ الـ DTO ════════════════════

        /// <summary>الأسماء والحجب وما تكفيه الحالة من الأعلام (القائمة والتفاصيل)</summary>
        public static SupervisionTenderDto Complete(SupervisionTenderDto dto, Viewer viewer)
        {
            var (status, path) = ((SupervisionTenderStatus)dto.Status, (SupervisionTenderPath)dto.Path);
            dto.PathName = SupervisionRules.Name(path);
            dto.StatusName = SupervisionRules.Name(status);
            dto.ClosingCauseName = dto.ClosingCause is int cause ? SupervisionRules.Name((SupervisionTenderClosingCause)cause) : null;
            dto.CurrencyName = SupervisionRules.Name((SupervisionCurrency)dto.Currency);
            dto.ContractStatusName = dto.ContractStatus is int contract ? SupervisionRules.Name((SupervisionContractStatus)contract) : null;
            dto.OffersValidUntil = dto.ClosesAt?.Date.AddDays(dto.OfferValidityDays);
            dto.HasSecretValue = dto.SecretValue != null;
            if (!CanSeeSecret(viewer)) dto.SecretValue = null;
            if (!viewer.Has(SupervisionPermissions.ViewEstimatedPrices)) dto.EstimatedValue = null;

            var open = SupervisionRules.IsOpen((SupervisionProjectStatus)dto.ProjectStatus);
            bool Can(string permission) => open && SupervisionRules.Can(viewer, permission, dto.BranchId);
            var draft = SupervisionTenderRules.IsEditable(status);
            dto.CanEdit = draft && Can(SupervisionPermissions.EditTender);
            dto.CanDelete = draft && dto.AttachmentsCount == 0 && Can(SupervisionPermissions.DeleteTender);
            dto.CanAttach = Can(SupervisionPermissions.EditTender);
            dto.CanApprove = draft && Can(SupervisionPermissions.ApproveTender);
            dto.CanReturnToDraft = status == SupervisionTenderStatus.Approved && Can(SupervisionPermissions.ApproveTender);
            dto.CanAnnounce = status == SupervisionTenderStatus.Approved && Can(SupervisionPermissions.AnnounceTender);
            dto.CanExtend = status == SupervisionTenderStatus.Receiving && Can(SupervisionPermissions.AnnounceTender);
            dto.CanReceiveBids = status == SupervisionTenderStatus.Receiving && Can(SupervisionPermissions.ReceiveBid);
            dto.CanRetender = SupervisionTenderRules.CanRetender(status) && dto.NextTenderId == null && Can(SupervisionPermissions.CreateTender);
            dto.CanAddComplaint = dto.BidsCount > 0 && Can(SupervisionPermissions.RecordComplaint);
            return dto;
        }

        public static bool CanSeeSecret(Viewer viewer) =>
            viewer.Has(SupervisionPermissions.ViewTenderSecretValue) || viewer.Has(SupervisionPermissions.SetTenderSecretValue);

        /// <summary>العملية ببنودها ومعاييرها وعروضها مرتبةً ووثائقها وما يمكن فعله الآن</summary>
        public async Task<SupervisionTenderDto> DetailAsync(int id, Viewer viewer)
        {
            var dto = await _service.GetDtoAsync(id) ?? throw new KeyNotFoundException("عملية التعاقد غير موجودة");
            var secret = dto.SecretValue;
            Complete(dto, viewer);
            dto.Items = await _service.GetItemsAsync(id, viewer.Has(SupervisionPermissions.ViewEstimatedPrices));
            dto.Criteria = await _service.GetCriteriaAsync(id);
            foreach (var criterion in dto.Criteria) criterion.PhaseName = SupervisionRules.Name((SupervisionTenderPhase)criterion.Phase);
            dto.Papers = await _service.GetPapersAsync(id);
            foreach (var paper in dto.Papers)
            {
                paper.KindName = SupervisionRules.Name((SupervisionDocumentKind)paper.Kind);
                paper.PhaseName = paper.Phase is int phase ? SupervisionRules.Name((SupervisionTenderPhase)phase) : null;
                paper.StatusName = SupervisionRules.Name((SupervisionDocumentStatus)paper.Status);
            }
            dto.Bids = await _bids.ListAsync(dto, viewer);
            AddFlags(dto, viewer);
            dto.Warnings = await WarningsAsync(dto, secret, viewer);
            if (dto.Status == (int)SupervisionTenderStatus.Draft) dto.ApprovalProblem = ApprovalProblem(dto);
            dto.CanApprove = dto.CanApprove && dto.ApprovalProblem == null;
            dto.MinAnnouncementDays = SupervisionTenderRules.MinAnnouncementDays((SupervisionTenderPath)dto.Path, await _kit.SettingsAsync(dto.BranchId));
            return dto;
        }

        /// <summary>القاعدة نفسها على ما قُرئ للعرض، بلا تحميل العملية مرة ثانية</summary>
        private static string? ApprovalProblem(SupervisionTenderDto dto) => SupervisionTenderRules.ApprovalProblem(new SupervisionTender
        {
            Path = (SupervisionTenderPath)dto.Path,
            Justification = dto.Justification,
            BudgetLine = dto.BudgetLine,
            ReservationNumber = dto.ReservationNumber,
            DocsPassScore = dto.DocsPassScore,
            TechnicalPassScore = dto.TechnicalPassScore,
            Criteria = dto.Criteria.Select(c => new SupervisionTenderCriterion { Phase = (SupervisionTenderPhase)c.Phase, Title = c.Title, MaxScore = c.MaxScore }).ToList()
        });

        private static void AddFlags(SupervisionTenderDto dto, Viewer viewer)
        {
            var status = (SupervisionTenderStatus)dto.Status;
            var open = SupervisionRules.IsOpen((SupervisionProjectStatus)dto.ProjectStatus);
            bool Can(string permission) => open && SupervisionRules.Can(viewer, permission, dto.BranchId);
            bool Has(SupervisionDocumentKind kind, Func<SupervisionTenderPaperDto, bool> where) => dto.Papers.Any(p => p.Kind == (int)kind && where(p));
            var signing = dto.Papers.Any(p => p.Status == (int)SupervisionDocumentStatus.PendingSignatures);
            var archived = (int)SupervisionDocumentStatus.Archived;
            var now = DateTime.Now;

            dto.CanSetSecretValue = !SupervisionTenderRules.IsClosed(status) && dto.Bids.All(b => b.Price == null) && Can(SupervisionPermissions.SetTenderSecretValue);
            dto.CanStartOpening = status == SupervisionTenderStatus.Receiving && now >= dto.ClosesAt
                && dto.Bids.Any(b => b.Status == (int)SupervisionBidStatus.Received) && Can(SupervisionPermissions.EvaluateBid);
            dto.CanOpenFinancial = status == SupervisionTenderStatus.ObjectionPeriod && now.Date > dto.ObjectionEndsOn && dto.PendingComplaintsCount == 0
                && Can(SupervisionPermissions.EvaluateBid);
            dto.CanAddSession = SupervisionTenderRules.PhaseOf(status) is { } phase && !Has(SupervisionDocumentKind.TenderSession, p => p.Phase == (int)phase)
                && Can(SupervisionPermissions.CreateTenderSession) ? (int)phase : null;
            dto.CanAddAward = status == SupervisionTenderStatus.FinancialOpening
                && Has(SupervisionDocumentKind.TenderSession, p => p.Phase == (int)SupervisionTenderPhase.Financial && p.Status == archived)
                && !Has(SupervisionDocumentKind.TenderAward, p => p.Status != archived) && Can(SupervisionPermissions.CreateTenderAward);
            dto.CanAddNotice = status == SupervisionTenderStatus.Awarded && dto.AwardDeadline == null
                && !Has(SupervisionDocumentKind.AwardNotice, p => p.Status != archived) && Can(SupervisionPermissions.CreateDocument);
            var awarded = status == SupervisionTenderStatus.Awarded && dto.ContractId == null;
            dto.CanCreateContract = awarded && Can(SupervisionPermissions.CreateContract);
            dto.CanRecordWinnerWithdrawal = awarded && !signing && Can(SupervisionPermissions.CloseTender);
            dto.CanFail = SupervisionTenderRules.CanFail(status) && !signing && Can(SupervisionPermissions.CloseTender);
            dto.CanCancel = SupervisionTenderRules.CanCancel(status) && dto.ContractId == null && !signing && Can(SupervisionPermissions.CloseTender);
        }

        /// <summary>تنبيهات لا تمنع: ما نصّ الدليل على إعلان الفشل بسببه يُذكر، والقرار للجنة ورئيس الفرع</summary>
        private async Task<List<string>> WarningsAsync(SupervisionTenderDto dto, decimal? secret, Viewer viewer)
        {
            List<string> warnings = [];
            var (status, path) = ((SupervisionTenderStatus)dto.Status, (SupervisionTenderPath)dto.Path);
            if (SupervisionTenderRules.IsClosed(status)) return warnings;

            if (SupervisionTenderRules.IsEditable(status) || status == SupervisionTenderStatus.Approved)
            {
                if ((await _boqs.GetForProjectAsync(dto.ProjectId)).FirstOrDefault(b => b.IsCurrent) is { } current && dto.Items.Any(i => i.BoqVersion != current.VersionNumber))
                    warnings.Add($"بنود من نسخة سابقة من جدول الكميات، والمعمول بها V{current.VersionNumber}");
                if (dto.InitialGuaranteeAmount == 0 && SupervisionTenderRules.HasDocuments(path)) warnings.Add("لا تأمين أولي مطلوب مع العروض");
                return warnings;
            }
            if (dto.ShortPeriodReason != null) warnings.Add($"مدة التقديم أقصر من المعتاد: {dto.ShortPeriodReason}");
            if (dto.PendingComplaintsCount > 0) warnings.Add($"تظلمات لم يُبتّ فيها: {dto.PendingComplaintsCount}");
            if (status == SupervisionTenderStatus.Receiving)
            {
                if (DateTime.Now >= dto.ClosesAt && dto.BidsCount == 0) warnings.Add("انتهى التقديم بلا عروض — مدّده أو أعلن فشل العملية");
                return warnings;
            }
            if (status == SupervisionTenderStatus.Awarded)
            {
                if (dto.AwardDeadline == null) warnings.Add("لم يُؤرشف إخطار الفائز بالترسية ومهلته");
                else if (dto.AwardDeadline < DateTime.Today && dto.ContractStatus is null or (int)SupervisionContractStatus.Preparing)
                    warnings.Add($"انتهت مهلة الفائز لاستكمال التعاقد ({dto.AwardDeadline:yyyy/MM/dd}) ولم يُوقَّع العقد");
                return warnings;
            }

            if (dto.ValidBidsCount == 0) warnings.Add("لا عرض ينافس — أعلن فشل العملية بسبب");
            else if (dto.ValidBidsCount == 1) warnings.Add(SupervisionTenderRules.LoneBid(path));
            if (dto.OffersValidUntil < DateTime.Today) warnings.Add($"انتهى التزام العارضين بعروضهم في {dto.OffersValidUntil:yyyy/MM/dd}");
            var prices = dto.Bids.Where(b => b.Price != null && SupervisionTenderRules.ReachedFinancial(path, (SupervisionBidStatus)b.Status)).Select(b => b.Price!.Value).ToList();
            if (prices.Count > 0)
            {
                if (CanSeeSecret(viewer) && secret is decimal limit && prices.Min() > limit) warnings.Add("كل الأسعار أعلى من السعر السري");
                if (dto.EstimatedValue is decimal estimate && prices.Min() > estimate) warnings.Add("كل الأسعار أعلى من الكلفة التقديرية");
            }
            return warnings;
        }
    }
}
