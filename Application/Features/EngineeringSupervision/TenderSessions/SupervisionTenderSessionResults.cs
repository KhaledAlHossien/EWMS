using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.TenderSessions
{
    /// <summary>
    /// جدول عروض محضر جلسة: حيٌّ من العروض ما دام مسودة أو بانتظار التواقيع، ويُثبَّت كما اعتُمد عند أرشفته فلا يغيّره ما بعده (ترسية،
    /// انسحاب فائز، جلسة تالية، إفراج عن تأمين).
    /// </summary>
    public static class SupervisionTenderSessionResults
    {
        /// <summary>عروض الجلسة: ما فُتح فيها، ومعه من أُخرج من المنافسة فيها</summary>
        public static bool Lists(SupervisionTenderPath path, SupervisionTenderPhase phase, SupervisionBidDto bid) => phase switch
        {
            SupervisionTenderPhase.Documents => true,
            SupervisionTenderPhase.Technical => bid.TechnicalScore != null || bid.Status == (int)SupervisionBidStatus.Qualified,
            _ => bid.Price != null || SupervisionTenderRules.ReachedFinancial(path, (SupervisionBidStatus)bid.Status)
        };

        /// <param name="tender">بمعاييرها</param>
        /// <param name="bids">عروضها كما هي عند أرشفة المحضر</param>
        public static List<SupervisionTenderSessionResult> Of(SupervisionTender tender, SupervisionTenderPhase phase, IReadOnlyCollection<SupervisionBidDto> bids)
        {
            var financial = phase == SupervisionTenderPhase.Financial;
            var results = bids.Where(b => Lists(tender.Path, phase, b)).Select(b =>
            {
                var status = StatusIn(tender.Path, phase, (SupervisionBidStatus)b.Status);
                return new SupervisionTenderSessionResult
                {
                    BidId = b.Id,
                    Status = status,
                    ExclusionReason = (int)status == b.Status ? b.ExclusionReason : null,
                    DocsScore = b.DocsScore,
                    TechnicalScore = phase == SupervisionTenderPhase.Documents ? null : b.TechnicalScore,
                    Price = financial ? b.Price : null,
                    DurationDays = financial ? b.DurationDays : null,
                    GuaranteeHeld = b.GuaranteeHeld,
                    GuaranteeExempt = b.GuaranteeExempt
                };
            }).ToList();

            var ranks = SupervisionTenderRules.Rank(tender.Path, tender.TechnicalWeightPercent,
                tender.Criteria.Where(c => c.Phase == SupervisionTenderPhase.Technical).Sum(c => c.MaxScore),
                results.Where(r => r.Price != null && SupervisionTenderRules.ReachedFinancial(tender.Path, r.Status)).Select(r => (r.BidId, r.TechnicalScore, r.Price!.Value)).ToList());
            foreach (var result in results)
                if (ranks.TryGetValue(result.BidId, out var rank))
                    (result.Rank, result.TechnicalPercent, result.FinancialPercent, result.FinalPercent) = (rank.Rank, rank.TechnicalPercent, rank.FinancialPercent, rank.FinalPercent);
            return results;
        }

        /// <summary>حالة العرض في جلسة سابقة لما بلغه بعدها: من جاوز مرحلة كان ناجحاً فيها. (عند الأرشفة لا فرق: لم يبلغ شيئاً بعدها.)</summary>
        private static SupervisionBidStatus StatusIn(SupervisionTenderPath path, SupervisionTenderPhase phase, SupervisionBidStatus status) => phase switch
        {
            _ when status is SupervisionBidStatus.Received or SupervisionBidStatus.Qualified or SupervisionBidStatus.Excluded or SupervisionBidStatus.Withdrawn => status,
            SupervisionTenderPhase.Documents => SupervisionBidStatus.Qualified,
            SupervisionTenderPhase.Technical => status == SupervisionBidStatus.TechnicallyFailed ? status : SupervisionBidStatus.TechnicallyPassed,
            _ => SupervisionTenderRules.IsDecided(status) ? SupervisionTenderRules.Finalist(path) : status
        };

        /// <summary>عروض المحضر المؤرشف وحدها بنتائجه، بلا تنبيهات اليوم. (نسبة السعر إلى السري والتقديري لمن يراهما، من السعر نفسه.)</summary>
        public static List<SupervisionBidDto> Restore(IEnumerable<SupervisionBidDto> bids, IReadOnlyCollection<SupervisionTenderSessionResult> results)
        {
            var stored = results.ToDictionary(r => r.BidId);
            var rows = bids.Where(b => stored.ContainsKey(b.Id)).ToList();
            foreach (var row in rows)
            {
                var result = stored[row.Id];
                (row.Status, row.StatusName, row.ExclusionReason) = ((int)result.Status, SupervisionRules.Name(result.Status), result.ExclusionReason);
                (row.DocsScore, row.TechnicalScore, row.Price, row.DurationDays) = (result.DocsScore, result.TechnicalScore, result.Price, result.DurationDays);
                (row.Rank, row.TechnicalPercent, row.FinancialPercent, row.FinalPercent) = (result.Rank, result.TechnicalPercent, result.FinancialPercent, result.FinalPercent);
                (row.GuaranteeHeld, row.GuaranteeExempt, row.Warnings) = (result.GuaranteeHeld, result.GuaranteeExempt, []);
                if (row.Price == null) (row.PercentOfSecret, row.PercentOfEstimate, row.ItemsTotal, row.OfferNotes) = (null, null, null, null);
            }
            return rows;
        }
    }
}
