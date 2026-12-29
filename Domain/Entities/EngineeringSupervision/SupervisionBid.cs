using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// عرض مقاول: سطر في سجل استلام الأوراق، ثم نتيجته في كل جلسة. سعره يبقى فارغاً حتى تصل العملية إلى فتح المالي. العلامة
    /// المالية والنتيجة الموزونة تُحسبان من أسعار العروض ولا تُخزَّنان.
    /// </summary>
    public class SupervisionBid
    {
        public int Id { get; set; }

        public int TenderId { get; set; }
        public SupervisionTender Tender { get; set; } = null!;

        public int ContractorId { get; set; }
        public SupervisionContractor Contractor { get; set; } = null!;

        /// <summary>تسلسله في سجل الاستلام، وبه تُفتح المغلفات المالية</summary>
        public int Sequence { get; set; }
        public DateTime ReceivedAt { get; set; }
        /// <summary>من سلّمه باليد</summary>
        public string? DeliveredBy { get; set; }
        public int ReceivedByUserId { get; set; }
        public User ReceivedBy { get; set; } = null!;
        public string? Notes { get; set; }

        public SupervisionBidStatus Status { get; set; }
        /// <summary>سبب الاستبعاد أو الرسوب أو الانسحاب (إلزامي معها — قيد CHECK)</summary>
        public string? ExclusionReason { get; set; }

        /// <summary>مجموعا علاماته (تفصيلهما في Scores)</summary>
        public decimal? DocsScore { get; set; }
        public decimal? TechnicalScore { get; set; }

        /// <summary>السعر المكتوب في عرضه، ومدته، وملاحظاته</summary>
        public decimal? Price { get; set; }
        public int? DurationDays { get; set; }
        public string? OfferNotes { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<SupervisionBidScore> Scores { get; set; } = [];
        public List<SupervisionBidPrice> Prices { get; set; } = [];
        public List<SupervisionChecklistAnswer> Answers { get; set; } = [];
        public List<SupervisionGuarantee> Guarantees { get; set; } = [];
    }
}
