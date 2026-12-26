namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>نسخة من جدول الكميات. estimatedTotal والأسعار null لمن لا يملك صلاحية رؤية الأسعار التقديرية (pricesHidden)</summary>
    public class SupervisionBoqDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public int VersionNumber { get; set; }
        public bool IsCurrent { get; set; }
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
        /// <summary>ملف Excel المستورد؛ null = إدخال يدوي</summary>
        public string? SourceFileName { get; set; }
        public int ItemsCount { get; set; }
        public decimal? EstimatedTotal { get; set; }
        public bool PricesHidden { get; set; }
        public string ImportedByName { get; set; } = string.Empty;
        public DateTime ImportedAt { get; set; }
        /// <summary>بنود عقود مربوطة بها: لا تُحذف</summary>
        public bool InUse { get; set; }
        public bool CanDelete { get; set; }
        /// <summary>في Get فقط</summary>
        public List<SupervisionBoqItemDto> Items { get; set; } = [];
    }
}
