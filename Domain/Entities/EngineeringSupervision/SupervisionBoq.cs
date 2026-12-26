using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// نسخة من جدول الكميات. كل استيراد نسخة جديدة والقديمة لا تُمس، فيبقى العقد على النسخة التي وُقّع عليها
    /// إن أُعيد فتح الدراسة V2. نسخة واحدة معمول بها لكل مشروع (فهرس فريد مرشَّح).
    /// </summary>
    public class SupervisionBoq
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public SupervisionProject Project { get; set; } = null!;

        /// <summary>1 ثم 2… داخل المشروع</summary>
        public int VersionNumber { get; set; }
        /// <summary>عملة الأسعار التقديرية</summary>
        public SupervisionCurrency Currency { get; set; }
        /// <summary>اسم ملف Excel المستورد — null = إدخال يدوي</summary>
        public string? SourceFileName { get; set; }
        /// <summary>النسخة المعمول بها</summary>
        public bool IsCurrent { get; set; }

        public int ImportedByUserId { get; set; }
        public User ImportedBy { get; set; } = null!;
        public DateTime ImportedAt { get; set; }

        public List<SupervisionBoqItem> Items { get; set; } = [];
    }
}
