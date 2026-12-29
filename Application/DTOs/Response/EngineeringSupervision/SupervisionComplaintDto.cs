namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionComplaintDto
    {
        public int Id { get; set; }
        public int TenderId { get; set; }
        public string TenderNumber { get; set; } = string.Empty;
        public string TenderTitle { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public int ProjectStatus { get; set; }
        public int BranchId { get; set; }
        public int ContractorId { get; set; }
        public string ContractorName { get; set; } = string.Empty;

        public DateTime FiledAt { get; set; }
        public string Text { get; set; } = string.Empty;
        public int Decision { get; set; }
        public string DecisionName { get; set; } = string.Empty;
        public string? DecisionNote { get; set; }
        public DateTime? DecidedAt { get; set; }
        public string? DecidedByName { get; set; }

        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        /// <summary>البت فيه، أو التراجع عن القرار</summary>
        public bool CanDecide { get; set; }
    }
}
