namespace Application.DTOs.Request.Reports
{
    public class ReportLogFilterDto
    {
        public string? ReportKey { get; set; }
        public string? Search { get; set; }   // اسم المستخدم
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
