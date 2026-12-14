namespace Application.DTOs.Response.Reports
{
    /// <summary>بيانات صفحة الطباعة A4: الترويسة (فرع الطابع) + الجدول كاملاً</summary>
    public class ReportPrintDto
    {
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public bool Landscape { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string FiltersText { get; set; } = string.Empty;
        public string PrintedBy { get; set; } = string.Empty;
        public DateTime PrintedAt { get; set; }
        public ReportTableDto Table { get; set; } = new();
    }
}
