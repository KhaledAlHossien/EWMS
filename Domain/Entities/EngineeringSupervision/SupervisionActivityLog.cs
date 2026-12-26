using Domain.Entities.Identity;
using Domain.Entities.Organization;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// سجل النشاط: إلحاقي لا يُعدَّل، مجمَّع على المشروع. منه تُعرف أسباب التعليق والإلغاء، وآخر تحديث للمشروع
    /// (تنبيه انقطاع التحديث).
    /// </summary>
    public class SupervisionActivityLog
    {
        public int Id { get; set; }

        /// <summary>فرع الإشراف؛ null لسجل مقاول عدّله من لا فرع له (مدير النظام) — المقاولون سجل مشترك</summary>
        public int? BranchId { get; set; }
        public Branch? Branch { get; set; }

        /// <summary>null لسجل مقاول أو إعداد</summary>
        public int? ProjectId { get; set; }
        public SupervisionProject? Project { get; set; }

        public SupervisionEntityType EntityType { get; set; }
        public int EntityId { get; set; }
        public SupervisionLogAction Action { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Details { get; set; }

        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
