using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// تعديل تاريخ النهاية المخطط لمشروع أو مرحلة أو مهمة (تمديد المدة — قرار المستخدم 2026-12-20) بسبب إلزامي: سجل لا يُعدَّل،
    /// يُحذف مع المشروع. EntityType = Project أو Stage أو Task، والعنوان لقطة من اسمها وقت التعديل.
    /// </summary>
    public class StudyEndDateChange
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        public StudyEntityType EntityType { get; set; }
        public int EntityId { get; set; }
        public string Title { get; set; } = string.Empty;

        public DateTime? OldEndDate { get; set; }
        public DateTime NewEndDate { get; set; }
        public string Reason { get; set; } = string.Empty;

        public int ChangedByUserId { get; set; }
        public User ChangedBy { get; set; } = null!;
        public DateTime ChangedAt { get; set; }
    }
}
