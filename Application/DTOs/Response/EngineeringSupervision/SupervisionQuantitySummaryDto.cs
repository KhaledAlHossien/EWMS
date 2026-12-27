namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>المنفَّذ من بنود العقد حتى آخر محضر حصر مؤرشف</summary>
    public class SupervisionQuantitySummaryDto
    {
        public int ContractId { get; set; }
        public string? ContractNumber { get; set; }
        public string ContractTitle { get; set; } = string.Empty;
        public string ContractorName { get; set; } = string.Empty;
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
        /// <summary>مجموع بنود العقد بأسعارها</summary>
        public decimal ItemsValue { get; set; }
        public decimal? MeasuredPercent { get; set; }
        public decimal? ExecutedValue { get; set; }

        /// <summary>محاضر الحصر المؤرشفة، وآخرها</summary>
        public int ReportsCount { get; set; }
        public int? LastReportId { get; set; }
        public string? LastReportNumber { get; set; }
        public DateTime? LastPeriodTo { get; set; }
        /// <summary>أُرشف محضر نهائي</summary>
        public bool HasFinalReport { get; set; }

        public List<SupervisionQuantitySummaryItemDto> Items { get; set; } = [];
    }
}
