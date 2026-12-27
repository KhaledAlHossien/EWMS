namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>خطوة في استلام العقد: نوع وثيقتها، وآخر وثيقة منه</summary>
    public class SupervisionAcceptanceStepDto
    {
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public string? PaperCode { get; set; }

        public int DocumentsCount { get; set; }
        /// <summary>آخر وثيقة منه: رقمها لمن يملك عرض نوعها، وحالتها للجميع. null = لم تُضف</summary>
        public int? DocumentId { get; set; }
        public string? Number { get; set; }
        public DateTime? DocumentDate { get; set; }
        public int? Status { get; set; }
        public string? StatusName { get; set; }
        /// <summary>تواقيعها الإلكترونية وما تم منها</summary>
        public int SignaturesCount { get; set; }
        public int SignedCount { get; set; }

        /// <summary>أُرشفت (ومحضر الاستلام بنتيجة غير الرفض)</summary>
        public bool Done { get; set; }
        /// <summary>أستطيع إضافة وثيقة منه الآن</summary>
        public bool CanCreate { get; set; }
        /// <summary>ما يمنع إضافتها في مرحلة العقد الآن؛ null = لا مانع أو تمت</summary>
        public string? BlockedReason { get; set; }
    }
}
