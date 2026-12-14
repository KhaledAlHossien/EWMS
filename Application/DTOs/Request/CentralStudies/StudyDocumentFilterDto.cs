namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>بحث المستندات: الحالة، نص (الرقم أو الجهة أو الكود)، الفرع (لنظرة المؤسسة)، الفترة</summary>
    public class StudyDocumentFilterDto
    {
        public int? Status { get; set; }
        public string? Search { get; set; }
        public int? BranchId { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        /// <summary>المشاريع فقط: مشاريع موقع واحد من سجل المواقع (تتجاهله بقية المستندات)</summary>
        public int? SiteId { get; set; }
        /// <summary>الطلبات والمشاريع فقط: فرع دراسة واحد (المركزية أو فرع جغرافي)</summary>
        public int? StudyBranchId { get; set; }
        /// <summary>معاملات الديوان فقط: مرحلة واحدة (5 = رفض مركزي بانتظار مدير المشاريع…)</summary>
        public int? DiwanStage { get; set; }
        /// <summary>المشاريع فقط: خطوة ضبط الجودة (2 = بانتظار ضبط الجودة — قائمة عمل قسم الجودة)</summary>
        public int? QualityPhase { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
