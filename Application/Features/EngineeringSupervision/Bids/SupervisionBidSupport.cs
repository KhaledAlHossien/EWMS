using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Bids
{
    /// <summary>
    /// ما تتشاركه عمليات العروض: التحميل بالحدّ، قفل المرحلة بمحضرها، الحفظ مع العملية، والـ DTO برتبته وأعلامه. رتبة العرض من مجموع
    /// العروض، فتُقرأ كلها معاً.
    /// </summary>
    public class SupervisionBidSupport
    {
        private readonly ISupervisionBidService _service;
        private readonly ISupervisionTenderService _tenders;
        private readonly ISupervisionChecklistService _checklists;
        private readonly SupervisionKit _kit;

        public SupervisionBidSupport(ISupervisionBidService service, ISupervisionTenderService tenders, ISupervisionChecklistService checklists, SupervisionKit kit)
        {
            _service = service;
            _tenders = tenders;
            _checklists = checklists;
            _kit = kit;
        }

        // ════════════════════ التحميل والحفظ ════════════════════

        public async Task<SupervisionBid> LoadAsync(int id, Viewer viewer)
        {
            var bid = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("العرض غير موجود");
            SupervisionRules.EnsureInScope(viewer, bid.Tender.Project.BranchId);
            return bid;
        }

        /// <summary>عرض يُعمل عليه: ضمن الحدّ ومشروع عمليته مفتوح</summary>
        public async Task<SupervisionBid> LoadOpenAsync(int id, Viewer viewer)
        {
            var bid = await LoadAsync(id, viewer);
            SupervisionRules.EnsureOpen(bid.Tender.Project);
            return bid;
        }

        /// <summary>عرض تعمل فيه جلسة هذه المرحلة الآن، ومحضرها لم يُرسل للتوقيع بعد</summary>
        public async Task<SupervisionBid> LoadInPhaseAsync(int id, SupervisionTenderPhase phase, string action, Viewer viewer)
        {
            var bid = await LoadOpenAsync(id, viewer);
            SupervisionTenderRules.Ensure(bid.Tender, SupervisionTenderRules.StatusOf(phase), action);
            if (!SupervisionTenderRules.InPhase(bid.Tender.Path, phase, bid.Status))
                throw new InvalidOperationException($"العرض {SupervisionRules.Name(bid.Status)}{(bid.ExclusionReason is string reason ? $": {reason}" : string.Empty)}");
            await EnsureUnlockedAsync(bid.Tender);
            return bid;
        }

        /// <summary>محضر جلسة المرحلة وصف العروض كما كانت: لا تتغير بعد إرساله للتوقيع حتى يعود مسودة</summary>
        public async Task EnsureUnlockedAsync(SupervisionTender tender)
        {
            if (LockOf(tender.Status, await _tenders.GetPapersAsync(tender.Id)) is { } session)
                throw new InvalidOperationException($"محضر الجلسة {session.Number} {SupervisionRules.Name((SupervisionDocumentStatus)session.Status)} — أعده إلى مسودة لتغيير العروض");
        }

        private static SupervisionTenderPaperDto? LockOf(SupervisionTenderStatus status, IEnumerable<SupervisionTenderPaperDto> papers) =>
            SupervisionTenderRules.PhaseOf(status) is { } phase
                ? papers.FirstOrDefault(p => p.Kind == (int)SupervisionDocumentKind.TenderSession && p.Phase == (int)phase
                    && p.Status is (int)SupervisionDocumentStatus.PendingSignatures or (int)SupervisionDocumentStatus.Archived)
                : null;

        /// <summary>يُحفظ العرض ومعه رمز تزامن عمليته، ثم يُسجَّل</summary>
        public async Task<SupervisionBidDto> SaveAsync(SupervisionBid bid, byte[]? rowVersion, Viewer viewer, SupervisionLogAction action, string verb, string? details = null)
        {
            var now = DateTime.Now;
            (bid.UpdatedAt, bid.Tender.UpdatedAt) = (now, now);
            await _service.UpdateAsync(bid, rowVersion);
            await LogAsync(bid, action, verb, details);
            return await DetailAsync(bid.TenderId, bid.Id, viewer);
        }

        /// <summary>«عرض المقاول في TN-26-0001»</summary>
        public static string Label(SupervisionBid bid) => $"عرض {bid.Contractor.Name} في {bid.Tender.Number}";

        public Task LogAsync(SupervisionBid bid, SupervisionLogAction action, string verb, string? details = null) =>
            _kit.LogAsync(bid.Tender.Project, SupervisionEntityType.Bid, bid.Id, action, $"{verb} {Label(bid)}", details);

        // ════════════════════ ما يُكتب عليه ════════════════════

        /// <summary>لكل مقاول عرض واحد في العملية (وفهرس فريد يحرسه)</summary>
        public static void EnsureOnly(SupervisionTender tender, int contractorId, int exceptBidId)
        {
            if (tender.Bids.FirstOrDefault(b => b.ContractorId == contractorId && b.Id != exceptBidId) is not { } other) return;
            throw new InvalidOperationException(other.Status == SupervisionBidStatus.Withdrawn
                ? $"سُجّل انسحاب {other.Contractor.Name} من هذه العملية — تراجع عن انسحابه بدل تسجيل عرض ثانٍ"
                : $"لـ{other.Contractor.Name} عرض مسجّل في هذه العملية (رقم {other.Sequence}) — لكل مقاول عرض واحد");
        }

        /// <summary>أسعار البنود المطروحة كلها، أو لا شيء (العرض بسعر إجمالي). السطور المحفوظة تُعدَّل في مكانها</summary>
        public static void ApplyPrices(SupervisionBid bid, IReadOnlyList<SupervisionBidPriceItemFormDto> forms)
        {
            var offered = bid.Tender.Items.Select(i => i.BoqItemId).ToHashSet();
            var existing = bid.Prices.ToDictionary(p => p.BoqItemId);
            HashSet<int> seen = [];
            foreach (var form in forms)
            {
                if (!offered.Contains(form.BoqItemId)) throw new KeyNotFoundException("بند غير مطروح في هذه العملية — أعد تحميل الصفحة");
                if (!seen.Add(form.BoqItemId)) throw new InvalidOperationException("بند مكرر في أسعار العرض");
                if (!existing.TryGetValue(form.BoqItemId, out var price)) bid.Prices.Add(price = new SupervisionBidPrice { BoqItemId = form.BoqItemId });
                price.UnitPrice = form.UnitPrice;
            }
            if (seen.Count > 0 && seen.Count < offered.Count) throw new InvalidOperationException($"بنود بلا سعر: {offered.Count - seen.Count} — تُسعَّر البنود كلها، أو يُكتب السعر الإجمالي وحده");
            bid.Prices.RemoveAll(p => !seen.Contains(p.BoqItemId));
        }

        /// <summary>مجموع بنود العرض (null = بلا أسعار إفرادية)؛ بعد تحميل أسعاره</summary>
        public static decimal? ItemsTotal(SupervisionBid bid)
        {
            if (bid.Prices.Count == 0) return null;
            var quantities = bid.Tender.Items.ToDictionary(i => i.BoqItemId, i => i.Quantity);
            var total = bid.Prices.Sum(p => SupervisionRules.LineTotal(quantities.GetValueOrDefault(p.BoqItemId), p.UnitPrice));
            return total <= SupervisionItemRules.MaxAmount ? total
                : throw new InvalidOperationException("مجموع بنود العرض أكبر من أن يُحفظ — راجع الكميات والأسعار");
        }

        /// <summary>إجابات بطاقة تحقق (null = بلا تغيير): بنودها المعمول بها أو ما أُجيب منها، وما لم يُرسل يعود «لم يُفحص»</summary>
        public static void ApplyAnswers(List<SupervisionChecklistAnswer> answers, IReadOnlyList<SupervisionChecklistAnswerFormDto>? forms, IReadOnlySet<int> activeItems)
        {
            if (forms == null) return;
            var existing = answers.ToDictionary(a => a.ItemId);
            HashSet<int> seen = [];
            foreach (var form in forms)
            {
                if (!seen.Add(form.ItemId)) throw new InvalidOperationException("بند مكرر في بطاقة التحقق");
                if (!existing.TryGetValue(form.ItemId, out var answer))
                {
                    if (!activeItems.Contains(form.ItemId)) throw new KeyNotFoundException("بند غير موجود في بطاقة التحقق — أعد تحميل الصفحة");
                    answers.Add(answer = new SupervisionChecklistAnswer { ItemId = form.ItemId });
                }
                (answer.IsAvailable, answer.Note) = (form.IsAvailable, SupervisionRules.Clean(form.Note));
            }
            answers.RemoveAll(a => !seen.Contains(a.ItemId));
        }

        // ════════════════════ الـ DTO ════════════════════

        /// <summary>عروض العملية برتبها وأعلامها</summary>
        public async Task<List<SupervisionBidDto>> ListAsync(int tenderId, Viewer viewer)
        {
            var tender = SupervisionTenderSupport.Complete(await _tenders.GetDtoAsync(tenderId) ?? throw new KeyNotFoundException("عملية التعاقد غير موجودة"), viewer);
            tender.Criteria = await _tenders.GetCriteriaAsync(tenderId);
            tender.Papers = await _tenders.GetPapersAsync(tenderId);
            return await ListAsync(tender, viewer);
        }

        /// <summary>عرض واحد بعلاماته وبطاقته وأسعاره، برتبته بين عروض عمليته</summary>
        public async Task<SupervisionBidDto> DetailAsync(int tenderId, int id, Viewer viewer)
        {
            var bid = (await ListAsync(tenderId, viewer)).FirstOrDefault(b => b.Id == id) ?? throw new KeyNotFoundException("العرض غير موجود");
            bid.Scores = await _service.GetScoresAsync(id, tenderId);
            foreach (var score in bid.Scores) score.PhaseName = SupervisionRules.Name((SupervisionTenderPhase)score.Phase);
            bid.Checklist = await _checklists.GetForBidAsync(id);
            bid.Prices = await _service.GetPricesAsync(id, tenderId);
            foreach (var price in bid.Prices) price.Total = price.UnitPrice is decimal unit ? SupervisionRules.LineTotal(price.Quantity, unit) : null;
            return bid;
        }

        /// <param name="tender">بمعاييرها ووثائقها، وقد حُجب عنها ما لا يراه المستخدم (Complete)</param>
        public async Task<List<SupervisionBidDto>> ListAsync(SupervisionTenderDto tender, Viewer viewer)
        {
            var bids = await _service.GetForTenderAsync(tender.Id);
            var (path, stage) = ((SupervisionTenderPath)tender.Path, (SupervisionTenderStatus)tender.Status);
            var ranks = SupervisionTenderRules.Rank(path, tender.TechnicalWeightPercent,
                tender.Criteria.Where(c => c.Phase == (int)SupervisionTenderPhase.Technical).Sum(c => c.MaxScore),
                bids.Where(b => b.Price != null && SupervisionTenderRules.ReachedFinancial(path, (SupervisionBidStatus)b.Status))
                    .Select(b => (b.Id, b.TechnicalScore, b.Price!.Value)).ToList());
            var locked = LockOf(stage, tender.Papers) != null;
            foreach (var bid in bids)
            {
                (bid.TenderNumber, bid.TenderTitle, bid.TenderStatus) = (tender.Number, tender.Title, tender.Status);
                bid.StatusName = SupervisionRules.Name((SupervisionBidStatus)bid.Status);
                if (ranks.TryGetValue(bid.Id, out var rank))
                    (bid.Rank, bid.TechnicalPercent, bid.FinancialPercent, bid.FinalPercent) = (rank.Rank, rank.TechnicalPercent, rank.FinancialPercent, rank.FinalPercent);
                bid.PercentOfSecret = SupervisionTenderRules.PercentOf(bid.Price, tender.SecretValue);
                bid.PercentOfEstimate = SupervisionTenderRules.PercentOf(bid.Price, tender.EstimatedValue);
                AddFlags(bid, tender, viewer, locked);
                AddWarnings(bid, tender);
            }
            return bids;
        }

        private static void AddFlags(SupervisionBidDto bid, SupervisionTenderDto tender, Viewer viewer, bool locked)
        {
            var (status, path, stage) = ((SupervisionBidStatus)bid.Status, (SupervisionTenderPath)tender.Path, (SupervisionTenderStatus)tender.Status);
            var open = SupervisionRules.IsOpen((SupervisionProjectStatus)tender.ProjectStatus);
            bool Can(string permission) => open && SupervisionRules.Can(viewer, permission, tender.BranchId);
            bool Works(SupervisionTenderPhase phase, string permission) =>
                !locked && stage == SupervisionTenderRules.StatusOf(phase) && SupervisionTenderRules.InPhase(path, phase, status) && Can(permission);

            var receiving = stage == SupervisionTenderStatus.Receiving && Can(SupervisionPermissions.ReceiveBid);
            bid.CanEdit = receiving && status == SupervisionBidStatus.Received;
            bid.CanDelete = receiving && bid.GuaranteesCount == 0 && bid.AttachmentsCount == 0;
            bid.CanWithdraw = !locked && SupervisionTenderRules.CanWithdraw(stage, status) && Can(SupervisionPermissions.ReceiveBid);
            bid.CanUndoWithdraw = !locked && status == SupervisionBidStatus.Withdrawn
                && SupervisionTenderRules.Restored(path, stage, bid.DocsScore, bid.TechnicalScore) != null && Can(SupervisionPermissions.ReceiveBid);
            bid.CanEvaluateDocuments = SupervisionTenderRules.HasDocuments(path) && Works(SupervisionTenderPhase.Documents, SupervisionPermissions.EvaluateBid);
            bid.CanEvaluateTechnical = SupervisionTenderRules.HasTechnical(path) && Works(SupervisionTenderPhase.Technical, SupervisionPermissions.EvaluateBid);
            bid.CanEnterPrice = Works(SupervisionTenderPhase.Financial, SupervisionPermissions.EnterBidPrices);
            bid.CanAttach = Can(SupervisionPermissions.ReceiveBid);
            bid.CanAddGuarantee = !SupervisionTenderRules.IsClosed(stage) && Can(SupervisionPermissions.CreateGuarantee);
        }

        /// <summary>تنبيهات لا تمنع، ومعها وضع المقاول ووثائقه من الخدمة؛ ولا تنبيه بعد انتهاء العملية</summary>
        private static void AddWarnings(SupervisionBidDto bid, SupervisionTenderDto tender)
        {
            if (!SupervisionTenderRules.StillCompeting((SupervisionTenderStatus)tender.Status, (SupervisionBidStatus)bid.Status))
            {
                bid.Warnings = [];
                return;
            }
            if (SupervisionTenderRules.GuaranteeProblem(tender.InitialGuaranteeAmount, (SupervisionCurrency)tender.Currency, bid.GuaranteeExempt, bid.GuaranteeHeld) is string guarantee)
                bid.Warnings.Add(guarantee);
            if (bid.Price is decimal price && bid.ItemsTotal is decimal total && price != total)
                bid.Warnings.Add($"سعره الإجمالي ({SupervisionChanges.Number(price)}) لا يساوي مجموع بنوده ({SupervisionChanges.Number(total)})");
            if (bid.DurationDays > tender.MaxDurationDays)
                bid.Warnings.Add($"مدته {SupervisionRules.DaysText(bid.DurationDays.Value)} أطول من المطلوب ({SupervisionRules.DaysText(tender.MaxDurationDays)})");
        }
    }
}
