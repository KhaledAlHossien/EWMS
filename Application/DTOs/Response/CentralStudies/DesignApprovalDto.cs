namespace Application.DTOs.Response.CentralStudies
{
    public class DesignApprovalDto
    {
        public int Id { get; set; }
        public int VersionId { get; set; }
        public string VersionLabel { get; set; } = string.Empty;
        public int DrawingId { get; set; }
        public string DrawingName { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string CdaNumber { get; set; } = string.Empty;
        public DateTime CdaDate { get; set; }
        public string? Content { get; set; }
        public string? TechnicalNotes { get; set; }
        public int Decision { get; set; }
        public string DecisionName { get; set; } = string.Empty;
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
        /// <summary>يُعدَّل ويُحذف قبل أول توقيع فقط</summary>
        public bool CanEdit { get; set; }
        public List<StudyApprovalDto> Approvals { get; set; } = [];
    }
}
