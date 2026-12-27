namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>متابعة ملاحظة من زيارة سابقة</summary>
    public class SupervisionVisitFollowUpFormDto
    {
        public int FindingId { get; set; }
        /// <summary>المعالجة المنفذة فعلياً</summary>
        public string? Treatment { get; set; }
        /// <summary>دليل الإغلاق ومن تحقق منه — إلزامي للإغلاق</summary>
        public string? Evidence { get; set; }
        /// <summary>1 مغلقة، 2 متابعة مطلوبة</summary>
        public int Result { get; set; }
        /// <summary>موعد معالجة جديد لما بقي مفتوحاً (فارغ = يبقى الموعد)</summary>
        public DateTime? DueDate { get; set; }
    }
}
