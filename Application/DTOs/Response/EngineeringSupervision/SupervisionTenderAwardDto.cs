namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>كتاب اعتماد الترسية (وفي members لجنة الجلسة المالية التي توقّعه)</summary>
    public class SupervisionTenderAwardDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();

        /// <summary>محضر الجلسة المالية الذي يعتمده</summary>
        public int SessionDocumentId { get; set; }
        public string SessionNumber { get; set; } = string.Empty;
        public DateTime SessionHeldAt { get; set; }

        public int BidId { get; set; }
        public string WinnerName { get; set; } = string.Empty;
        public string? WinnerCompany { get; set; }
        /// <summary>سعر العرض ومدته كما قُدّما</summary>
        public decimal? OfferPrice { get; set; }
        public int? OfferDurationDays { get; set; }
        /// <summary>أوصى به محضر الجلسة</summary>
        public bool IsRecommended { get; set; }
        public int? ReserveBidId { get; set; }
        public string? ReserveName { get; set; }

        public decimal Value { get; set; }
        public int DurationDays { get; set; }
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
    }
}
