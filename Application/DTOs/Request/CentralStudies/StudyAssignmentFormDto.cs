namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>التكليف الداخلي (IPA) — RequestId يُقرأ عند الإنشاء فقط</summary>
    public class StudyAssignmentFormDto
    {
        public int RequestId { get; set; }
        public int FollowingDepartmentId { get; set; }
        public DateTime AssignmentDate { get; set; }
        /// <summary>يُستخدم عند غياب رقم أرشيف ديوان الإدارة من الطلب المرتبط.</summary>
        public string? AdminArchiveNumber { get; set; }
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
        /// <summary>1 عاجل جداً وسري، 2 عاجل، 3 عادي</summary>
        public int Priority { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
