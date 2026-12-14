using Domain.Entities.Identity;
using Domain.Enums.AssignedTasks;

namespace Domain.Entities.AssignedTasks
{
    /// <summary>
    /// قالب مهمة شخصي (قرار المستخدم 2026-10-08): عنوان ووصف وأولوية ومدة تسليم وبنود تحقق جاهزة يُنشأ منها مهام جديدة بنقرة.
    /// القالب خاص بصاحبه (لا يراه غيره)، واسمه فريد عنده.
    /// </summary>
    public class AssignedTaskTemplate
    {
        public int Id { get; set; }
        public int OwnerUserId { get; set; }
        public User OwnerUser { get; set; } = null!;

        public string Name { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public AssignedTaskPriority Priority { get; set; } = AssignedTaskPriority.Normal;
        /// <summary>مدة التسليم بالأيام من تاريخ الإنشاء (null = بلا موعد)</summary>
        public int? DefaultDueDays { get; set; }

        public ICollection<AssignedTaskTemplateItem> Items { get; set; } = new List<AssignedTaskTemplateItem>();
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
