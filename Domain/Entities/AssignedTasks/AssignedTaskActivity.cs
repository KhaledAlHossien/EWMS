using Domain.Entities.Identity;
using Domain.Enums.AssignedTasks;

namespace Domain.Entities.AssignedTasks
{
    /// <summary>سجل المهمة: الإنشاء، تغيير الحالة، التعليقات، التفويض، التعديل</summary>
    public class AssignedTaskActivity
    {
        public int Id { get; set; }
        public int AssignedTaskId { get; set; }
        public AssignedTask AssignedTask { get; set; } = null!;
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public AssignedTaskActivityType Type { get; set; }
        public string Text { get; set; } = string.Empty;
        public AssignedTaskStatus? FromStatus { get; set; }
        public AssignedTaskStatus? ToStatus { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
