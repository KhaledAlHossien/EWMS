namespace Domain.Entities.AssignedTasks
{
    /// <summary>بند في قائمة تحقق المهمة (خطوات صغيرة داخل المهمة نفسها، بلا مهام فرعية)</summary>
    public class AssignedTaskChecklistItem
    {
        public int Id { get; set; }
        public int AssignedTaskId { get; set; }
        public AssignedTask AssignedTask { get; set; } = null!;

        public string Text { get; set; } = string.Empty;
        public bool IsDone { get; set; }
        public DateTime? DoneAt { get; set; }
        public int SortOrder { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
