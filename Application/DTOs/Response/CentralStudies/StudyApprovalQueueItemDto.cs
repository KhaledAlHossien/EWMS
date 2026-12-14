namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>سطر في «بانتظار توقيعي»</summary>
    public class StudyApprovalQueueItemDto
    {
        public int ApprovalId { get; set; }
        public int OwnerType { get; set; }
        public string OwnerTypeName { get; set; } = string.Empty;
        public int OwnerId { get; set; }
        public string OwnerNumber { get; set; } = string.Empty;
        public string OwnerTitle { get; set; } = string.Empty;
        public int SignerRole { get; set; }
        public string SignerRoleName { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
    }
}
