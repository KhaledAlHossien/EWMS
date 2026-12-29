namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>عرض مقاول. العلامات والأسعار الإفرادية وبطاقة المتطلبات في التفاصيل فقط</summary>
    public class SupervisionBidDto
    {
        public int Id { get; set; }
        public int TenderId { get; set; }
        public string TenderNumber { get; set; } = string.Empty;
        public string TenderTitle { get; set; } = string.Empty;
        public int TenderStatus { get; set; }
        public int ContractorId { get; set; }
        public string ContractorName { get; set; } = string.Empty;
        public string? ContractorCompany { get; set; }

        /// <summary>تسلسله في سجل الاستلام</summary>
        public int Sequence { get; set; }
        public DateTime ReceivedAt { get; set; }
        public string? DeliveredBy { get; set; }
        public string ReceivedByName { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        /// <summary>سبب الاستبعاد أو الرسوب أو الانسحاب</summary>
        public string? ExclusionReason { get; set; }

        public decimal? DocsScore { get; set; }
        public decimal? TechnicalScore { get; set; }
        public decimal? Price { get; set; }
        public int? DurationDays { get; set; }
        public string? OfferNotes { get; set; }
        /// <summary>مجموع أسعار بنوده (الكمية × السعر الإفرادي)؛ null = بلا أسعار بنود</summary>
        public decimal? ItemsTotal { get; set; }

        /// <summary>رتبته بين العروض المسعّرة (1 = الأول)، والمتساويان برتبة واحدة</summary>
        public int? Rank { get; set; }
        /// <summary>العلامة الفنية من مئة، والمالية (أقل سعر ÷ سعره × 100)، والنتيجة الموزونة (المسار 3 وحده)</summary>
        public decimal? TechnicalPercent { get; set; }
        public decimal? FinancialPercent { get; set; }
        public decimal? FinalPercent { get; set; }
        /// <summary>سعره % من السعر السري ومن الكلفة التقديرية (لمن يراهما)</summary>
        public decimal? PercentOfSecret { get; set; }
        public decimal? PercentOfEstimate { get; set; }

        /// <summary>التأمين الأولي المحجوز بعملة العملية، ومعفى منه</summary>
        public decimal GuaranteeHeld { get; set; }
        public bool GuaranteeExempt { get; set; }
        public int GuaranteesCount { get; set; }
        public int AttachmentsCount { get; set; }
        public List<string> Warnings { get; set; } = [];

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        // ==================== التفاصيل ====================
        public List<SupervisionBidScoreDto> Scores { get; set; } = [];
        /// <summary>بطاقة متطلبات المقاول: كل بنودها، والمجاب منها بإجابته</summary>
        public List<SupervisionChecklistAnswerDto> Checklist { get; set; } = [];
        public List<SupervisionBidPriceDto> Prices { get; set; } = [];

        // ==================== ما يستطيعه المستخدم الآن ====================
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public bool CanWithdraw { get; set; }
        public bool CanUndoWithdraw { get; set; }
        public bool CanEvaluateDocuments { get; set; }
        public bool CanEvaluateTechnical { get; set; }
        public bool CanEnterPrice { get; set; }
        public bool CanAttach { get; set; }
        public bool CanAddGuarantee { get; set; }
    }
}
