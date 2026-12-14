using Domain.Entities.Identity;
using Domain.Enums.AssignedTasks;

namespace Domain.Entities.AssignedTasks
{
    /// <summary>ربط مهمة بسجل في نظام آخر (طلب صيانة / إجازة / موقع)؛ يرى المستخدمُ بيانات السجل فقط إن كان يحق له عرضه</summary>
    public class AssignedTaskLink
    {
        public int Id { get; set; }
        public int AssignedTaskId { get; set; }
        public AssignedTask AssignedTask { get; set; } = null!;
        public TaskLinkType EntityType { get; set; }
        public int EntityId { get; set; }
        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
