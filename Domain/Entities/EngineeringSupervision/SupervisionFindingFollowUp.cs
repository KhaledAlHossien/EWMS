using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>ما وُجد من ملاحظة سابقة في زيارة لاحقة: المعالجة المنفذة ودليلها، أُغلقت أم تُرحَّل. مرة لكل زيارة</summary>
    public class SupervisionFindingFollowUp
    {
        public int Id { get; set; }

        public int FindingId { get; set; }
        public SupervisionFinding Finding { get; set; } = null!;
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>المعالجة المنفذة فعلياً</summary>
        public string? Treatment { get; set; }
        /// <summary>دليل الإغلاق ومن تحقق منه — إلزامي للإغلاق</summary>
        public string? Evidence { get; set; }
        public SupervisionFollowUpResult Result { get; set; }
        /// <summary>موعد معالجة جديد لما تُرحَّل متابعته (فارغ = يبقى الموعد)</summary>
        public DateTime? DueDate { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
