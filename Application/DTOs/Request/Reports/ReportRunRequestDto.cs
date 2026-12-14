namespace Application.DTOs.Request.Reports
{
    /// <summary>قيم فلاتر التقرير: مفتاح الفلتر ← قيمته (نص؛ التاريخ yyyy-MM-dd)</summary>
    public class ReportRunRequestDto
    {
        public Dictionary<string, string?> Filters { get; set; } = [];
    }
}
