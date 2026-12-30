using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>
    /// المصدر الوحيد لقواعد عملية التعاقد: مراحل كل مسار، وما يُسمح به في كل حالة. التقييم والتنسيب في
    /// SupervisionTenderRules.Evaluation.cs، ووثائقها (المحاضر والترسية والإخطار) في SupervisionTenderDocumentRules.
    /// </summary>
    public static partial class SupervisionTenderRules
    {
        public static string Number(int year, int sequence) => $"TN-{year % 100:D2}-{sequence:D4}";

        /// <summary>«TN-26-0001 — موضوعها» للسجل والإشعارات</summary>
        public static string Label(SupervisionTender tender) => $"{tender.Number} — {tender.Title}";

        // ════════════════════ المسارات ════════════════════

        /// <summary>مغلف وثائق يُقيَّم قبل المالي: المناقصة ومتعدد المراحل</summary>
        public static bool HasDocuments(SupervisionTenderPath path) => path != SupervisionTenderPath.Direct;

        /// <summary>مغلف فني، وترسية بنتيجة موزونة: متعدد المراحل وحده</summary>
        public static bool HasTechnical(SupervisionTenderPath path) => path == SupervisionTenderPath.MultiStage;

        public static bool HasPhase(SupervisionTenderPath path, SupervisionTenderPhase phase) => phase switch
        {
            SupervisionTenderPhase.Documents => HasDocuments(path),
            SupervisionTenderPhase.Technical => HasTechnical(path),
            _ => true
        };

        public static SupervisionTenderStatus StatusOf(SupervisionTenderPhase phase) => phase switch
        {
            SupervisionTenderPhase.Documents => SupervisionTenderStatus.DocumentsOpening,
            SupervisionTenderPhase.Technical => SupervisionTenderStatus.TechnicalEvaluation,
            _ => SupervisionTenderStatus.FinancialOpening
        };

        /// <summary>جلسة الفض التي تعمل فيها العملية الآن (null = ليست في فض)</summary>
        public static SupervisionTenderPhase? PhaseOf(SupervisionTenderStatus status) => status switch
        {
            SupervisionTenderStatus.DocumentsOpening => SupervisionTenderPhase.Documents,
            SupervisionTenderStatus.TechnicalEvaluation => SupervisionTenderPhase.Technical,
            SupervisionTenderStatus.FinancialOpening => SupervisionTenderPhase.Financial,
            _ => null
        };

        /// <summary>أول فتح بعد انتهاء الاستلام: المباشر بلا وثائق فيبدأ بالمالي</summary>
        public static SupervisionTenderStatus FirstOpening(SupervisionTenderPath path) =>
            HasDocuments(path) ? SupervisionTenderStatus.DocumentsOpening : SupervisionTenderStatus.FinancialOpening;

        /// <summary>أين تصير العملية باعتماد محضر الوثائق</summary>
        public static SupervisionTenderStatus AfterDocuments(SupervisionTenderPath path) =>
            HasTechnical(path) ? SupervisionTenderStatus.TechnicalEvaluation : SupervisionTenderStatus.FinancialOpening;

        // ════════════════════ حالة العملية ════════════════════

        public static bool IsEditable(SupervisionTenderStatus status) => status == SupervisionTenderStatus.Draft;

        /// <summary>انتهى أمرها: وُقّع عقدها أو فشلت أو أُلغيت (لا تمنع إكمال المشروع أو إلغاءه)</summary>
        public static bool IsClosed(SupervisionTenderStatus status) =>
            status is SupervisionTenderStatus.Contracted or SupervisionTenderStatus.Failed or SupervisionTenderStatus.Cancelled;

        /// <summary>يُعلن الفشل بعد الإعلان وقبل الترسية (لا عروض، أو عرض وحيد، أو أسعار فوق التقدير…)</summary>
        public static bool CanFail(SupervisionTenderStatus status) =>
            status is >= SupervisionTenderStatus.Receiving and <= SupervisionTenderStatus.FinancialOpening;

        /// <summary>تُلغى ما لم ينتهِ أمرها؛ والمرساة بلا عقد قائم (يفحصه المعالج)</summary>
        public static bool CanCancel(SupervisionTenderStatus status) => !IsClosed(status);

        /// <summary>
        /// تصنيف سبب الفشل حين لا يختاره المستخدم: من عدد العروض وحده. الأسعار لا تُستنتج، فتصنيفها يكشف التقدير والسعر السري
        /// </summary>
        /// <param name="tender">العملية بعروضها قبل أن تتغير حالتها</param>
        public static SupervisionTenderClosingCause FailureCause(SupervisionTender tender)
        {
            if (tender.Bids.All(b => b.Status == SupervisionBidStatus.Withdrawn)) return SupervisionTenderClosingCause.NoBids;
            return tender.Bids.Count(b => StillCompeting(tender.Status, b.Status)) switch
            {
                0 => SupervisionTenderClosingCause.AllExcluded,
                1 => SupervisionTenderClosingCause.SingleBid,
                _ => SupervisionTenderClosingCause.Other
            };
        }

        public static bool CanRetender(SupervisionTenderStatus status) =>
            status is SupervisionTenderStatus.Failed or SupervisionTenderStatus.Cancelled;

        public static void Ensure(SupervisionTender tender, SupervisionTenderStatus status, string action)
        {
            if (tender.Status != status)
                throw new InvalidOperationException($"عملية التعاقد {SupervisionRules.Name(tender.Status)} — {action} وهي {SupervisionRules.Name(status)}");
        }

        /// <summary>ما ينقص المسودة لاعتمادها للإعلان (null = مكتملة)</summary>
        public static string? ApprovalProblem(SupervisionTender tender)
        {
            if (tender.Path == SupervisionTenderPath.Direct)
                return tender.Justification == null ? "اكتب مبرر الشراء المباشر أو سند التراضي قبل اعتماده" : null;
            if (tender.BudgetLine == null || tender.ReservationNumber == null)
                return "لا إعلان بلا اعتماد مالي — اكتب بند الموازنة ورقم حجز الاعتماد";
            return CriteriaProblem(tender, SupervisionTenderPhase.Documents, tender.DocsPassScore)
                ?? (HasTechnical(tender.Path) ? CriteriaProblem(tender, SupervisionTenderPhase.Technical, tender.TechnicalPassScore ?? 0) : null);
        }

        /// <summary>
        /// بعد كل حفظ للمسودة: مكتملة منذ متى، أو ناقصة. true = اكتملت بهذا الحفظ (أو حُفظت بعد إعادتها)، فيُخبر من يعتمدها
        /// </summary>
        public static bool MarkReady(SupervisionTender tender, DateTime now)
        {
            var wasReady = tender.ReadyAt != null;
            tender.ReadyAt = ApprovalProblem(tender) == null ? tender.ReadyAt ?? now : null;
            return !wasReady && tender.ReadyAt != null;
        }

        private static string? CriteriaProblem(SupervisionTender tender, SupervisionTenderPhase phase, decimal pass)
        {
            var total = tender.Criteria.Where(c => c.Phase == phase).Sum(c => c.MaxScore);
            var name = phase == SupervisionTenderPhase.Documents ? "الوثائق" : "المغلف الفني";
            return total == 0 ? $"أضف معايير تقييم {name}"
                : total < pass ? $"مجموع علامات {name} ({SupervisionChanges.Number(total)}) أقل من حد النجاح ({SupervisionChanges.Number(pass)})"
                : null;
        }

        // ════════════════════ الإعلان والاستلام ════════════════════

        /// <summary>أقل مدة للتقديم في هذا المسار: من الإعدادات، والمباشر بلا حد</summary>
        public static int MinAnnouncementDays(SupervisionTenderPath path, SupervisionSettings settings) => HasDocuments(path) ? settings.MinAnnouncementDays : 0;

        /// <summary>مدة إعلان أقصر من الإعدادات بقرار معلل؛ والشراء المباشر بلا حد أدنى</summary>
        public static string? PeriodProblem(SupervisionTenderPath path, DateTime opensAt, DateTime closesAt, int minDays, string? reason)
        {
            if (closesAt <= opensAt) return "نهاية التقديم بعد بدايته";
            if (path == SupervisionTenderPath.Direct || reason != null || (closesAt.Date - opensAt.Date).Days >= minDays) return null;
            return $"مدة التقديم أقل من {SupervisionRules.DaysText(minDays)} — مدّدها أو اكتب القرار المعلل بتقصيرها";
        }

        /// <summary>ما يمنع تسجيل عرض استُلم في هذا الوقت (null = لا مانع). يُسجَّل بعد انتهاء المدة ما استُلم خلالها، حتى يبدأ الفتح</summary>
        public static string? ReceiveProblem(SupervisionTender tender, DateTime receivedAt, DateTime now)
        {
            if (tender.Status != SupervisionTenderStatus.Receiving)
                return $"عملية التعاقد {SupervisionRules.Name(tender.Status)} — تُسجَّل العروض ما دام الاستلام مفتوحاً";
            if (receivedAt > now) return "وقت الاستلام لا يكون في المستقبل";
            if (receivedAt < tender.OpensAt) return $"وقت الاستلام قبل بداية التقديم ({tender.OpensAt:yyyy/MM/dd HH:mm})";
            return receivedAt > tender.ClosesAt ? $"وصل العرض بعد نهاية التقديم ({tender.ClosesAt:yyyy/MM/dd HH:mm}) — لا يُقبل" : null;
        }

        public static string? OpeningProblem(SupervisionTender tender, DateTime now)
        {
            if (tender.Status != SupervisionTenderStatus.Receiving) return $"عملية التعاقد {SupervisionRules.Name(tender.Status)} — يبدأ الفتح بعد استلام العروض";
            if (now < tender.ClosesAt) return $"التقديم مفتوح حتى {tender.ClosesAt:yyyy/MM/dd HH:mm} — لا تُفتح العروض قبله";
            return tender.Bids.Any(b => b.Status == SupervisionBidStatus.Received) ? null : "لا عروض لفتحها — مدّد التقديم أو أعلن فشل العملية بسبب";
        }

        // ════════════════════ حالة العرض ════════════════════

        /// <summary>حالة عرض وصل إلى المالي في هذا المسار: وبها تُحسب المنافسة، وإليها يعود حين يُتراجع عن الترسية</summary>
        public static SupervisionBidStatus Finalist(SupervisionTenderPath path) =>
            HasTechnical(path) ? SupervisionBidStatus.TechnicallyPassed
            : HasDocuments(path) ? SupervisionBidStatus.Qualified
            : SupervisionBidStatus.Received;

        /// <summary>عرض مسعَّر ما زال ينافس في المالي: يُوصى به، أو يُرسى عليه، أو يُجعل احتياطاً</summary>
        /// <param name="label">اسمه في رسالة الرفض: «العرض الموصى به»</param>
        public static SupervisionBid PricedFinalist(SupervisionTender tender, int bidId, string label)
        {
            var bid = tender.Bids.FirstOrDefault(b => b.Id == bidId) ?? throw new KeyNotFoundException($"{label} غير موجود في هذه العملية");
            if (bid.Status != Finalist(tender.Path)) throw new InvalidOperationException($"{label} ({bid.Contractor.Name}) {SupervisionRules.Name(bid.Status)} — اختر عرضاً ينافس");
            return bid.Price != null ? bid : throw new InvalidOperationException($"{label} ({bid.Contractor.Name}) لم يُدخل سعره");
        }

        /// <summary>وصل إلى المالي، ولو حُسمت الترسية بعده</summary>
        public static bool ReachedFinancial(SupervisionTenderPath path, SupervisionBidStatus status) => status == Finalist(path) || IsDecided(status);

        /// <summary>حسمته الترسية: فائز أو احتياط أو غير فائز</summary>
        public static bool IsDecided(SupervisionBidStatus status) =>
            status is SupervisionBidStatus.Awarded or SupervisionBidStatus.Reserve or SupervisionBidStatus.NotAwarded;

        /// <summary>ما زال ينافس (أو فاز ولم يُوقّع عقده): تأمينه الأولي يبقى محجوزاً</summary>
        public static bool StillCompeting(SupervisionTenderStatus tender, SupervisionBidStatus bid) =>
            !IsClosed(tender) && bid is not (SupervisionBidStatus.Excluded or SupervisionBidStatus.TechnicallyFailed
                or SupervisionBidStatus.NotAwarded or SupervisionBidStatus.Withdrawn);

        /// <summary>ينسحب العرض ما دام ينافس وقبل الترسية؛ وبعدها يُسجَّل انسحاب الفائز</summary>
        public static bool CanWithdraw(SupervisionTenderStatus tender, SupervisionBidStatus bid) =>
            tender is >= SupervisionTenderStatus.Receiving and <= SupervisionTenderStatus.FinancialOpening
            && bid is SupervisionBidStatus.Received or SupervisionBidStatus.Qualified or SupervisionBidStatus.TechnicallyPassed;

        /// <summary>
        /// حالة عرض تُراجَع عن انسحابه: مما قُيّم منه حتى مرحلة العملية. null = فاتته مرحلة وهو منسحب فلا يعود
        /// </summary>
        public static SupervisionBidStatus? Restored(SupervisionTenderPath path, SupervisionTenderStatus tender, decimal? docsScore, decimal? technicalScore)
        {
            if (tender is < SupervisionTenderStatus.Receiving or > SupervisionTenderStatus.FinancialOpening) return null;
            if (!HasDocuments(path) || tender == SupervisionTenderStatus.Receiving) return SupervisionBidStatus.Received;
            if (tender == SupervisionTenderStatus.DocumentsOpening) return docsScore == null ? SupervisionBidStatus.Received : SupervisionBidStatus.Qualified;
            if (docsScore == null) return null;
            if (!HasTechnical(path)) return SupervisionBidStatus.Qualified;
            if (technicalScore != null) return SupervisionBidStatus.TechnicallyPassed;
            return tender == SupervisionTenderStatus.TechnicalEvaluation ? SupervisionBidStatus.Qualified : null;
        }

        /// <summary>العروض التي تعمل فيها جلسة المرحلة: من وصل إليها، ومن قُيّم فيها</summary>
        public static bool InPhase(SupervisionTenderPath path, SupervisionTenderPhase phase, SupervisionBidStatus status) => phase switch
        {
            SupervisionTenderPhase.Documents => status is SupervisionBidStatus.Received or SupervisionBidStatus.Qualified or SupervisionBidStatus.Excluded,
            SupervisionTenderPhase.Technical => status is SupervisionBidStatus.Qualified or SupervisionBidStatus.TechnicallyPassed or SupervisionBidStatus.TechnicallyFailed,
            _ => status == Finalist(path)
        };

        /// <summary>عرض لم تنتهِ منه جلسة المرحلة: لم يُقيَّم، أو لم يُدخل سعره</summary>
        public static bool IsUnfinished(SupervisionTenderPath path, SupervisionTenderPhase phase, SupervisionBidStatus status, bool priced) => phase switch
        {
            SupervisionTenderPhase.Documents => status == SupervisionBidStatus.Received,
            SupervisionTenderPhase.Technical => status == SupervisionBidStatus.Qualified,
            _ => status == Finalist(path) && !priced
        };

        // ════════════════════ الترسية ════════════════════

        /// <summary>كتاب الترسية اعتُمد: فائز واحتياط، والباقون غير فائزين (والمستبعد والراسب والمنسحب كما هم)</summary>
        public static void Award(SupervisionTender tender, int bidId, int? reserveBidId)
        {
            foreach (var bid in tender.Bids.Where(b => ReachedFinancial(tender.Path, b.Status)))
                bid.Status = bid.Id == bidId ? SupervisionBidStatus.Awarded
                    : bid.Id == reserveBidId ? SupervisionBidStatus.Reserve
                    : SupervisionBidStatus.NotAwarded;
            tender.Status = SupervisionTenderStatus.Awarded;
        }

        /// <summary>عادت العملية إلى ما قبل الترسية (كتابها أُعيد مسودة، أو انسحب فائزها): المتنافسون كما كانوا</summary>
        public static void Unaward(SupervisionTender tender)
        {
            foreach (var bid in tender.Bids.Where(b => IsDecided(b.Status))) bid.Status = Finalist(tender.Path);
            tender.Status = SupervisionTenderStatus.FinancialOpening;
            (tender.AwardDeadline, tender.DeadlineAlertAt, tender.SigningAlertAt) = (null, null, null);
        }

        /// <summary>العملية تتبع عقدها: وُقّع = انتهت به، وأُعيد إلى الإعداد أو أُلغي = عادت مرساة تنتظر عقداً. يُحفظ مع العقد</summary>
        public static void FollowContract(SupervisionContract contract, DateTime now)
        {
            if (contract.Tender is not { } tender) return;
            tender.Status = contract.Status is SupervisionContractStatus.Preparing or SupervisionContractStatus.Cancelled
                ? SupervisionTenderStatus.Awarded : SupervisionTenderStatus.Contracted;
            tender.UpdatedAt = now;
        }
    }
}
