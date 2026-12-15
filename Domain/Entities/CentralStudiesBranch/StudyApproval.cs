using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// سطر توقيع مطلوب على مستند، بترتيبه. مالك واحد فقط (قوس حصري، قيد CHECK): التكليف أو الرد أو أمر البدء أو CDA أو المشروع.
    /// يحفظ الموقّع ومسماه ونسخة توقيعه لحظة القرار، فإعادة الطباعة لا تتغير.
    /// </summary>
    public class StudyApproval
    {
        public int Id { get; set; }

        public int? AssignmentId { get; set; }
        public StudyAssignment? Assignment { get; set; }
        public int? ResponseId { get; set; }
        public StudyAssignmentResponse? Response { get; set; }
        public int? StartOrderId { get; set; }
        public StudyStartOrder? StartOrder { get; set; }
        public int? DesignApprovalId { get; set; }
        public DesignApproval? DesignApproval { get; set; }
        public int? ProjectId { get; set; }
        public StudyProject? Project { get; set; }
        public int? DiwanTransactionId { get; set; }
        public StudyDiwanTransaction? DiwanTransaction { get; set; }
        /// <summary>الجدول الزمني لتنفيذ المشروع (2026-12-10): سطوره منفصلة عن تسليم المشروع (ProjectId)</summary>
        public int? ScheduleProjectId { get; set; }
        public StudyProject? ScheduleProject { get; set; }
        /// <summary>اعتماد خطوة ضبط الجودة (2026-12-12): ضبط الجودة ثم رئيس الفرع — سطوره منفصلة عن التسليم والمخطط</summary>
        public int? QualityProjectId { get; set; }
        public StudyProject? QualityProject { get; set; }

        public int? SignerUserId { get; set; }
        public User? Signer { get; set; }

        public int? SignatureId { get; set; }
        public UserSignature? Signature { get; set; }

        public StudySignerRole SignerRole { get; set; }
        public int SortOrder { get; set; }
        public StudyDecision Decision { get; set; }
        /// <summary>المسمى الوظيفي لحظة القرار (اسم دور الموقّع)</summary>
        public string? JobTitle { get; set; }
        public DateTime? DecidedAt { get; set; }
        public string? Note { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
