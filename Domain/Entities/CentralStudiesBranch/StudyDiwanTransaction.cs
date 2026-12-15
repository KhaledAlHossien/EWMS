using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// معاملة الديوان (DWN) — مستند من مستندات الدراسة بين إشعار الرد المعتمد وأمر البدء، واحدة لكل رد (ResponseId فريد).
    /// موظف الديوان يسجّل الصادر والرد المركزي (رقمه وتاريخه) ويرفق صورة الكتاب ويرسلها؛ رئيس الفرع يقرأ الكتاب ويحيلها إلى
    /// مدير المشاريع بموافقة (← أمر البدء) أو برفض (← تعديل تخطيطي أو فني للرد)، أو يعيدها إلى الديوان. بعد اعتماد الرد المعدّل
    /// يسجّل الديوان صادراً جديداً على المعاملة نفسها (جولة جديدة). كل إحالة تُحفظ جولةً في StudyDiwanRounds.
    /// </summary>
    public class StudyDiwanTransaction : IStudyDocument
    {
        public int Id { get; set; }

        public int ResponseId { get; set; }
        public StudyAssignmentResponse Response { get; set; } = null!;

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;

        public string TransactionNumber { get; set; } = string.Empty;   // DWN-26-0001

        /// <summary>كتاب الصادر إلى الديوان المركزي (الجولة الحالية)</summary>
        public string DispatchNumber { get; set; } = string.Empty;
        public DateTime DispatchDate { get; set; }

        /// <summary>كتاب الرد المركزي (الجولة الحالية، يُكمَل قبل الإرسال إلى رئيس الفرع)</summary>
        public string? ReplyNumber { get; set; }
        public DateTime? ReplyDate { get; set; }
        /// <summary>رد الديوان المركزي في الجولة الحالية شفهي: تاريخه فقط، بلا رقم ولا صورة كتاب (ReplyNumber = null)</summary>
        public bool ReplyIsVerbal { get; set; }
        /// <summary>قرار الجولة الحالية كما حدّده رئيس الفرع عند الإحالة؛ فارغ قبلها</summary>
        public StudyDiwanDecision? CentralDecision { get; set; }

        public string? Notes { get; set; }

        public StudyDiwanStage Stage { get; set; } = StudyDiwanStage.Registering;
        /// <summary>رقم الجولة الحالية (1 أول صادر؛ يزيد عند تسجيل صادر جديد بعد اعتماد الرد المعدّل)</summary>
        public int RoundNumber { get; set; } = 1;

        public StudyDocumentStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<StudyDiwanRound> Rounds { get; set; } = [];
    }
}
