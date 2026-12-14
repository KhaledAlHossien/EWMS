namespace Application.DTOs.Response.AssignedTasks
{
    /// <summary>بطاقة مهمة على لوحة المهام</summary>
    public class AssignedTaskCardDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;   // Low | Normal | High | Urgent
        public string PriorityAr { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;     // Todo | InProgress | Done
        public string StatusAr { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public bool IsOverdue { get; set; }

        public string TargetType { get; set; } = string.Empty; // Department | Office | User
        public string TargetName { get; set; } = string.Empty;
        public string TargetPath { get; set; } = string.Empty; // الفرع / القسم / المكتب

        public int CreatedByUserId { get; set; }
        public string CreatedByName { get; set; } = string.Empty;

        public int? ParentTaskId { get; set; }
        public string? ParentTitle { get; set; }
        public int SubTasksTotal { get; set; }
        public int SubTasksDone { get; set; }
        public int CommentsCount { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        /// <summary>هل يستطيع المستخدم الحالي سحبها بين الأعمدة (هو الجهة المسؤولة عن تنفيذها)</summary>
        public bool CanChangeStatus { get; set; }
        /// <summary>الحالات التي يستطيع المستخدم الحالي نقل المهمة إليها الآن (Todo | InProgress | InReview | Done) — منها يُبنى السحب والأزرار</summary>
        public List<string> AllowedStatuses { get; set; } = [];
        /// <summary>إعادة المهمة من المراجعة إلى التنفيذ من المُسنِد تحتاج سبباً</summary>
        public bool NeedsReturnNote { get; set; }
        public int AttachmentsCount { get; set; }
        public int ChecklistTotal { get; set; }
        public int ChecklistDone { get; set; }
        /// <summary>من يعمل عليها من الجهة المنفِّذة («أتولّى هذه المهمة»)</summary>
        public int? ClaimedByUserId { get; set; }
        public string? ClaimedByName { get; set; }
    }
}
