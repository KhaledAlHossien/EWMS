using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>إنذار مقاول في عقد: المخالفة، والمطلوب منه، ومهلته. نص الكتاب في ملخص وثيقته</summary>
    public class SupervisionWarning
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        public SupervisionWarningReason Reason { get; set; }
        public string RequiredAction { get; set; } = string.Empty;
        /// <summary>آخر يوم لتنفيذ المطلوب</summary>
        public DateTime Deadline { get; set; }
        /// <summary>متى نُبّه المتابع إلى انتهاء المهلة</summary>
        public DateTime? DeadlineNotifiedAt { get; set; }
    }
}
