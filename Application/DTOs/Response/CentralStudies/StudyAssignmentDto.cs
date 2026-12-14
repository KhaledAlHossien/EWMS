namespace Application.DTOs.Response.CentralStudies
{
    public class StudyAssignmentDto : StudyDocumentDtoBase
    {
        public int Id { get; set; }
        public int RequestId { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public string MainBeneficiary { get; set; } = string.Empty;
        public string? SubBeneficiary { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int FollowingDepartmentId { get; set; }
        public string FollowingDepartmentName { get; set; } = string.Empty;
        public string AssignmentNumber { get; set; } = string.Empty;
        public DateTime AssignmentDate { get; set; }
        public string? ProjectCode { get; set; }
        public decimal? AllocatedBudget { get; set; }
        /// <summary>الميزانية المرصودة للجهة المستفيدة (اختيارية) — غير الميزانية المخصصة</summary>
        public decimal? BeneficiaryBudget { get; set; }
        public string ScopeSummary { get; set; } = string.Empty;
        public bool NeedsTechnicalEvaluation { get; set; }
        public bool NeedsResourceEstimate { get; set; }
        public bool NeedsPreliminaryBudget { get; set; }
        public bool NeedsFinalRecommendation { get; set; }
        public DateTime ReferralDate { get; set; }
        public DateTime ResponseDeadline { get; set; }
        public int Priority { get; set; }
        public string PriorityName { get; set; } = string.Empty;
        public bool CanCreateResponse { get; set; }
    }
}
