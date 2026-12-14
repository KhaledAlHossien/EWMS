namespace Application.DTOs.Response.Reports
{
    public class ReportLogDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string ReportKey { get; set; } = string.Empty;
        public string ReportTitle { get; set; } = string.Empty;
        public string Format { get; set; } = string.Empty;   // Excel | طباعة
        public string Filters { get; set; } = string.Empty;
        public int RowCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
