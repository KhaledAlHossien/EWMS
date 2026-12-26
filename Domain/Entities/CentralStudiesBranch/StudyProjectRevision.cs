using Domain.Entities.Identity;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// إصدار جديد لمشروع مُسلَّم (V2، V3… — قرار المستخدم 2026-12-20): يُعاد فتح المشروع المكتمل بسبب، فيعود إلى مراحل العمل
    /// للأقسام المشاركة ثم ضبط الجودة وحدها، ويكتمل من جديد بتوقيع رئيس الفرع على اعتماد الجودة (لا تُعاد سلسلة المستندات قبله،
    /// ولا الجدول الزمني ولا الطباعة والأرشفة ولا التسليم بعده). سطر لكل إعادة فتح؛ بيانات الإصدار الأول تبقى على المشروع.
    /// </summary>
    public class StudyProjectRevision
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        /// <summary>رقم الإصدار الذي فُتح (2 للإعادة الأولى)</summary>
        public int Version { get; set; }
        public string Reason { get; set; } = string.Empty;

        public int ReopenedByUserId { get; set; }
        public User ReopenedBy { get; set; } = null!;
        public DateTime ReopenedAt { get; set; }

        /// <summary>تاريخا الإصدار السابق: نهايته المخططة وانتهاؤه الفعلي (للسجل)</summary>
        public DateTime PreviousPlannedEndDate { get; set; }
        public DateTime? PreviousActualEndDate { get; set; }

        /// <summary>اكتمال هذا الإصدار (توقيع رئيس الفرع على اعتماد ضبط الجودة)؛ null = جارٍ</summary>
        public DateTime? CompletedAt { get; set; }
    }
}
