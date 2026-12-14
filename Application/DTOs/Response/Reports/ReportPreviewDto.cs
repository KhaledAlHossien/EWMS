namespace Application.DTOs.Response.Reports
{
    public class ReportPreviewDto
    {
        public string FiltersText { get; set; } = string.Empty;
        public ReportTableDto Table { get; set; } = new();
    }
}
