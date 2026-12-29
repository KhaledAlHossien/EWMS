namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>كتاب اعتماد الترسية على محضر الجلسة المالية المؤرشف</summary>
    public class SupervisionTenderAwardFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>عند الإضافة فقط</summary>
        public int TenderId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        public string? Summary { get; set; }
        /// <summary>الفائز؛ null عند الإضافة = ما أوصى به المحضر، وعند التعديل = بلا تغيير</summary>
        public int? BidId { get; set; }
        /// <summary>الاحتياط إن اعتذر الفائز (اختياري)</summary>
        public int? ReserveBidId { get; set; }
        /// <summary>قيمة العقد القادم: سعر العرض أو أقل منه بالتفاوض؛ null = سعر العرض</summary>
        public decimal? Value { get; set; }
        /// <summary>مدته بالأيام؛ null = مدة العرض</summary>
        public int? DurationDays { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
