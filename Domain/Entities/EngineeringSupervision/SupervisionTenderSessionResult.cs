using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// نتيجة عرض في محضر جلسة مؤرشف، كما كانت يوم اعتماده: حالة العرض ورتبته تتغيران بعده بالترسية والانسحاب والجلسات التالية،
    /// والمحضر الموقّع لا يتغير.
    /// </summary>
    public class SupervisionTenderSessionResult
    {
        public int SessionDocumentId { get; set; }
        public SupervisionTenderSession Session { get; set; } = null!;
        public int BidId { get; set; }
        public SupervisionBid Bid { get; set; } = null!;

        public SupervisionBidStatus Status { get; set; }
        public string? ExclusionReason { get; set; }
        public decimal? DocsScore { get; set; }
        public decimal? TechnicalScore { get; set; }
        public decimal? Price { get; set; }
        public int? DurationDays { get; set; }

        public int? Rank { get; set; }
        public decimal? TechnicalPercent { get; set; }
        public decimal? FinancialPercent { get; set; }
        public decimal? FinalPercent { get; set; }

        /// <summary>التأمين الأولي المحجوز يومها، أو أنه معفى منه</summary>
        public decimal GuaranteeHeld { get; set; }
        public bool GuaranteeExempt { get; set; }
    }
}
