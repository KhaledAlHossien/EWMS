using Application.Features.Maintenance;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>
    /// قواعد وثائق التعاقد (محضر الجلسة 62، وكتاب الترسية 63، وإخطارها 64): متى يحين وقتها، وما ينقصها، ومتى يُتراجع عنها. تستدعيها
    /// SupervisionDocumentRules، ويفحص المعالج ما بُني على الوثيقة بعينها.
    /// </summary>
    public static class SupervisionTenderDocumentRules
    {
        public static readonly SupervisionDocumentKind[] Sessions = [SupervisionDocumentKind.TenderSession];
        public static readonly SupervisionDocumentKind[] Awards = [SupervisionDocumentKind.TenderAward];

        /// <summary>قرار اللجنة التي تعقد جلسة المرحلة: الفنية للوثائق والفني، والمالية للمالي</summary>
        public static SupervisionDocumentKind CommitteeOf(SupervisionTenderPhase phase) =>
            phase == SupervisionTenderPhase.Financial ? SupervisionDocumentKind.FinancialOpeningCommittee : SupervisionDocumentKind.TechnicalOpeningCommittee;

        /// <summary>ما يمنع الوثيقة في مرحلة العملية (null = لا مانع): للإضافة والإرسال للتوقيع والأرشفة معاً</summary>
        public static string? StageProblem(SupervisionDocumentKind kind, SupervisionTenderFacts tender)
        {
            var now = $"عملية التعاقد {SupervisionRules.Name(tender.Status)}";
            switch (kind)
            {
                case SupervisionDocumentKind.TenderSession when tender.Phase is { } phase && tender.Status != SupervisionTenderRules.StatusOf(phase):
                    return SupervisionTenderRules.HasPhase(tender.Path, phase)
                        ? $"{now} — محضر جلسة {SupervisionRules.Name(phase)} حين تصل إليها" : $"مسار «{SupervisionRules.Name(tender.Path)}» بلا جلسة {SupervisionRules.Name(phase)}";
                case SupervisionDocumentKind.TenderAward when tender.Status != SupervisionTenderStatus.FinancialOpening:
                    return $"{now} — كتاب الترسية بعد محضر الجلسة المالية";
                case SupervisionDocumentKind.TenderAward when tender.WinnerStatus is { } winner && winner != SupervisionTenderRules.Finalist(tender.Path):
                    return $"العرض المختار {SupervisionRules.Name(winner)} — اختر عرضاً ينافس";
                case SupervisionDocumentKind.TenderAward when tender.ReserveStatus is { } reserve && reserve != SupervisionTenderRules.Finalist(tender.Path):
                    return $"العرض الاحتياط {SupervisionRules.Name(reserve)} — اختر غيره أو اتركه فارغاً";
                case SupervisionDocumentKind.AwardNotice when tender.Status != SupervisionTenderStatus.Awarded:
                    return $"{now} — الإخطار بعد اعتماد كتاب الترسية";
                case SupervisionDocumentKind.AwardNotice when tender.AwardDeadline != null:
                    return $"أُخطر الفائز، ومهلته حتى {tender.AwardDeadline:yyyy/MM/dd} — أعد إخطاره إلى مسودة لتصحيحه";
                default:
                    return null;
            }
        }

        /// <summary>ما ينقص محضر جلسة قبل إرساله للتوقيع (null = مكتمل)</summary>
        public static string? SessionProblem(SupervisionDocumentContent content)
        {
            if (!content.SourceArchived) return "قرار تشكيل لجنة الفض لم يُعتمد — يُوقَّع ويُؤرشف قبل محضرها";
            if (content.Session is not { } session) return null;
            if (session.Unfinished > 0)
                return session.Phase == SupervisionTenderPhase.Financial ? $"عروض لم تُدخل أسعارها: {session.Unfinished}" : $"عروض لم تُقيَّم: {session.Unfinished}";
            if (!session.AllDeclared && !content.HasSummary) return "إقرار لم تقرّ به اللجنة — اشرحه في ملخص المحضر";
            if (session.Phase != SupervisionTenderPhase.Financial) return null;
            return session.RecommendedStatus switch
            {
                null => content.HasSummary ? null : "اختر العرض الموصى بالترسية عليه، أو اكتب في الملخص توصية اللجنة بإعلان الفشل وسببها",
                SupervisionBidStatus.Received or SupervisionBidStatus.Qualified or SupervisionBidStatus.TechnicallyPassed =>
                    session.IsUnanimous == null ? "حدّد: التوصية بالإجماع أم بالأغلبية" : null,
                { } status => $"العرض الموصى به {SupervisionRules.Name(status)} — اختر عرضاً ينافس"
            };
        }

        /// <summary>ما ينقص كتاب الترسية قبل إرساله للتوقيع (null = مكتمل): محضره معتمد، وما فيه يطابق المحضر والعرض كما هما الآن</summary>
        public static string? AwardProblem(SupervisionDocumentContent content)
        {
            if (!content.SourceArchived) return "محضر الجلسة المالية لم يُعتمد — يُوقَّع ويُؤرشف قبل كتاب الترسية";
            if (content.Award is not { } award) return null;
            if (award.Price is not decimal price) return "العرض المختار لم يُدخل سعره";
            if (award.Value > price) return $"قيمة الترسية أكبر من سعر العرض ({SupervisionChanges.Number(price)}) — صحّحها";
            return award.IsRecommended || content.HasSummary ? null : NotRecommended;
        }

        public const string NotRecommended = "العرض المختار غير ما أوصى به المحضر — اكتب السبب في الملخص";

        /// <summary>ما يمنع إعادة وثيقة مؤرشفة إلى مسودة (null = لا مانع)</summary>
        public static string? ReturnProblem(SupervisionDocumentKind kind, SupervisionTenderFacts tender)
        {
            var moved = $"عملية التعاقد {SupervisionRules.Name(tender.Status)} — لا يُتراجع عن الوثيقة";
            switch (kind)
            {
                case SupervisionDocumentKind.TenderSession when tender.Phase == SupervisionTenderPhase.Documents:
                    if (tender.Status != SupervisionTenderRules.AfterDocuments(tender.Path)) return moved;
                    return tender.HasPrices ? "أُدخلت أسعار العروض — لا يُعاد تقييم الوثائق بعد معرفتها" : null;
                case SupervisionDocumentKind.TenderSession when tender.Phase == SupervisionTenderPhase.Technical:
                    if (tender.Status is not (SupervisionTenderStatus.ObjectionPeriod or SupervisionTenderStatus.FinancialOpening)) return moved;
                    return tender.HasPrices ? "أُدخلت أسعار العروض — لا يُعاد التقييم الفني بعد معرفتها" : null;
                case SupervisionDocumentKind.TenderSession:
                    return tender.Status == SupervisionTenderStatus.FinancialOpening ? null : moved;
                case SupervisionDocumentKind.TenderAward:
                    if (tender.WinnerStatus == SupervisionBidStatus.Awarded) return tender.Status == SupervisionTenderStatus.Awarded ? null : moved;
                    return "انسحب الفائز بهذه الترسية — يبقى كتابها سجلاً لما كان";
                case SupervisionDocumentKind.AwardNotice:
                    if (tender.Status != SupervisionTenderStatus.Awarded) return moved;
                    return tender.AwardDeadline == null ? "إخطار لترسية انسحب فائزها — يبقى سجلاً لما كان" : null;
                default:
                    return null;
            }
        }

        /// <summary>وقت الجلسة: بعد نهاية التقديم وضمن مدة عمل لجنتها، ولا يسبق وقوعها</summary>
        public static string? HeldAtProblem(DateTime heldAt, DateTime closesAt, DateTime committeeDate, DateTime? committeeUntil, DateTime now)
        {
            if (heldAt > now) return "وقت الجلسة لا يكون في المستقبل — يُكتب المحضر بعد انعقادها";
            if (heldAt < closesAt) return $"الجلسة قبل نهاية التقديم ({closesAt:yyyy/MM/dd HH:mm})";
            if (heldAt.Date < committeeDate.Date) return $"الجلسة قبل قرار تشكيل لجنتها ({committeeDate:yyyy/MM/dd})";
            return heldAt.Date > committeeUntil?.Date ? $"الجلسة بعد انتهاء مدة عمل لجنتها ({committeeUntil:yyyy/MM/dd}) — اختر لجنة سارية" : null;
        }

        /// <summary>
        /// من يصوّت في اللجنتين الفنية والمالية للعملية نفسها (null = لا أحد). المنظم مراقب لا يصوّت فيحضر الاثنتين.
        /// </summary>
        public static string? OverlapProblem(IEnumerable<SupervisionCommitteeMember> first, IEnumerable<SupervisionCommitteeMember> second)
        {
            var others = second.Where(Votes).ToLookup(Key);
            var both = first.Where(Votes).SelectMany(m => others[Key(m)]).Select(m => m.User?.FullName ?? m.PersonName).Distinct().ToList();
            return both.Count == 0 ? null : $"عضو يصوّت في لجنتي الفض الفنية والمالية معاً لهذه العملية: {string.Join("، ", both)} — لا تُجمع العضويتان";
        }

        /// <summary>متمم مكتوب في قرار تشكيل اللجنة نفسها: يوقّع المحضر مرتين</summary>
        public static string? DuplicateProblem(IEnumerable<SupervisionCommitteeMember> committee, IEnumerable<SupervisionCommitteeMember> complementary)
        {
            var members = committee.ToLookup(Key);
            var both = complementary.SelectMany(m => members[Key(m)]).Select(m => m.User?.FullName ?? m.PersonName).Distinct().ToList();
            return both.Count == 0 ? null : $"المتمم مكتوب في قرار تشكيل اللجنة: {string.Join("، ", both)} — احذفه من المتممين";
        }

        private static bool Votes(SupervisionCommitteeMember member) => member.Role != SupervisionCommitteeRole.Organizer;

        private static string Key(SupervisionCommitteeMember member) =>
            member.UserId is int id ? $"#{id}" : MaintenanceClients.NormalizeName(member.PersonName ?? string.Empty);
    }
}
