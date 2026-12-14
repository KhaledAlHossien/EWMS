namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>سطر توقيع على مستند</summary>
    public class StudyApprovalDto
    {
        public int Id { get; set; }
        public int SignerRole { get; set; }
        public string SignerRoleName { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public int Decision { get; set; }
        public string DecisionName { get; set; } = string.Empty;
        public int? SignerUserId { get; set; }
        public string? SignerName { get; set; }
        public string? JobTitle { get; set; }
        public bool HasSignature { get; set; }
        public DateTime? DecidedAt { get; set; }
        public string? Note { get; set; }
        /// <summary>المستخدم الحالي يستطيع التوقيع على هذا السطر الآن</summary>
        public bool CanDecide { get; set; }
        /// <summary>
        /// ما يمنع الاعتماد على هذا السطر الآن، والرفض يبقى متاحاً (null = لا مانع). يُملأ لسطر يستطيع المستخدم توقيعه فقط،
        /// اليوم في إشعار الرد: جزء الموقّع ناقص (StudyResponseParts)
        /// </summary>
        public string? BlockedReason { get; set; }
    }
}
