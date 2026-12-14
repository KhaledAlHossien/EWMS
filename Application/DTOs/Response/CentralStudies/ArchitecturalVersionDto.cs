namespace Application.DTOs.Response.CentralStudies
{
    public class ArchitecturalVersionDto
    {
        public int Id { get; set; }
        public int DrawingId { get; set; }
        public int VersionNumber { get; set; }
        public string Label { get; set; } = string.Empty;
        public DateTime VersionDate { get; set; }
        public string? Content { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public int? DesignApprovalId { get; set; }
        public string? DesignApprovalNumber { get; set; }
        public int? DesignApprovalDecision { get; set; }
    }
}
