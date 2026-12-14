namespace Application.DTOs.Response.ToDoLists
{
    public class ToDoItemResponseDto
    {
        public int Id { get; set; }
        public int ToDoListId { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool IsDone { get; set; }
        public DateTime? DoneAt { get; set; }
        public int SortOrder { get; set; }

        public string Note { get; set; } = string.Empty;
        public bool IsImportant { get; set; }
        public string Color { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public bool IsOverdue { get; set; }
        /// <summary>Daily | Weekly | Monthly، أو null</summary>
        public string? Repeat { get; set; }
        public string? RepeatAr { get; set; }
        public DateTime? LastCompletedAt { get; set; }
        /// <summary>المهمة المرتبطة في لوحة المهام (إن وُجدت)؛ Available=false إن لم يعد يحق لك عرضها (بلا بياناتها)</summary>
        public ToDoLinkedTaskDto? LinkedTask { get; set; }
    }
}
