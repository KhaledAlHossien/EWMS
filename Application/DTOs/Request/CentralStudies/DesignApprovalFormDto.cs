namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>اعتماد المخططات الأولي (CDA) — VersionId عند الإنشاء فقط</summary>
    public class DesignApprovalFormDto
    {
        public int VersionId { get; set; }
        public DateTime CdaDate { get; set; }
        public string? Content { get; set; }
        public string? TechnicalNotes { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
