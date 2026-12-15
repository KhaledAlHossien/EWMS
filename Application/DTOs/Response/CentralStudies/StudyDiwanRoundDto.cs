namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>جولة مغلقة من معاملة الديوان</summary>
    public class StudyDiwanRoundDto
    {
        public int RoundNumber { get; set; }
        public string DispatchNumber { get; set; } = string.Empty;
        public DateTime DispatchDate { get; set; }
        /// <summary>null حين كان الرد شفهياً</summary>
        public string? ReplyNumber { get; set; }
        public bool ReplyIsVerbal { get; set; }
        public DateTime ReplyDate { get; set; }
        public int CentralDecision { get; set; }
        public string CentralDecisionName { get; set; } = string.Empty;
        public int ReferredByUserId { get; set; }
        public string ReferredByName { get; set; } = string.Empty;
        public DateTime ReferredAt { get; set; }
        public string? ReferralNote { get; set; }
        /// <summary>1 تخطيطي، 2 فني — فارغ للموافقة أو قبل اختيار مدير المشاريع</summary>
        public int? RevisionKind { get; set; }
        public string? RevisionKindName { get; set; }
        public string? RevisionByName { get; set; }
        public DateTime? RevisionAt { get; set; }
        public string? RevisionReason { get; set; }
    }
}
