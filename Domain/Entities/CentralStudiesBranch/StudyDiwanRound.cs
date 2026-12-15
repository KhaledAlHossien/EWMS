using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// جولة من جولات المعاملة (لا تُعدَّل بعد إغلاقها): تُكتب عند إحالة رئيس الفرع وتحفظ صادرها وردها وقراره،
    /// ثم يُكمَل فيها اختيار مدير المشاريع (نوع التعديل وسببه) إن كان القرار رفضاً.
    /// </summary>
    public class StudyDiwanRound
    {
        public int Id { get; set; }

        public int TransactionId { get; set; }
        public StudyDiwanTransaction Transaction { get; set; } = null!;

        public int RoundNumber { get; set; }

        public string DispatchNumber { get; set; } = string.Empty;
        public DateTime DispatchDate { get; set; }
        /// <summary>null حين كان رد الجولة شفهياً</summary>
        public string? ReplyNumber { get; set; }
        public bool ReplyIsVerbal { get; set; }
        public DateTime ReplyDate { get; set; }

        public StudyDiwanDecision CentralDecision { get; set; }
        public int ReferredByUserId { get; set; }
        public User ReferredBy { get; set; } = null!;
        public DateTime ReferredAt { get; set; }
        /// <summary>ملاحظة رئيس الفرع (سبب الرفض المركزي إلزامي)</summary>
        public string? ReferralNote { get; set; }

        public StudyDiwanRevision? RevisionKind { get; set; }
        public int? RevisionByUserId { get; set; }
        public User? RevisionBy { get; set; }
        public DateTime? RevisionAt { get; set; }
        public string? RevisionReason { get; set; }
    }
}
