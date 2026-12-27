namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>
    /// نتائج الزيارة كما كُتبت على الورقة، تُدخل بعد العودة وتُعدَّل حتى الأرشفة. القوائم الثلاث كاملة: ما غاب عن القائمة يُحذف،
    /// وقائمة null = بلا تغيير.
    /// </summary>
    public class SupervisionVisitResultsDto
    {
        /// <summary>تاريخ الزيارة ووقتها الفعلي</summary>
        public DateTime VisitedAt { get; set; }
        /// <summary>ممثل الجهة المنفذة</summary>
        public string? ContractorRepresentative { get; set; }
        public string? SiteEngineer { get; set; }
        /// <summary>الأعمال الجاري تنفيذها ومواقعها</summary>
        public string? WorksInProgress { get; set; }
        /// <summary>نسبة الإنجاز التقديرية بحجم العمل (0–100)</summary>
        public decimal? WorkProgressPercent { get; set; }
        /// <summary>التوصيات والقرارات المطلوبة</summary>
        public string? Recommendations { get; set; }
        /// <summary>جهة الإحالة أو التنسيق</summary>
        public string? ReferredTo { get; set; }
        public DateTime? NextVisitDate { get; set; }
        /// <summary>من خرج فعلاً؛ null = كما سُجّل</summary>
        public List<SupervisionPersonFormDto>? People { get; set; }
        public List<SupervisionVisitFindingFormDto>? Findings { get; set; }
        public List<SupervisionVisitCheckFormDto>? Checks { get; set; }
        public List<SupervisionVisitFollowUpFormDto>? FollowUps { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
