namespace Application.Features.AssignedTasks
{
    /// <summary>طلب إنشاء مهمة (من النموذج، أو من قالب، أو من العامل الدوري)</summary>
    public sealed record NewTaskSpec(
        string Title, string Description, int Priority, DateTime? DueDate,
        string? TargetType, int TargetId, int? ParentTaskId,
        IReadOnlyList<string>? Checklist = null,
        /// <summary>غير null = مهمة دورية: يُكتب في السجل والإشعار بدل «أنشأ المهمة»</summary>
        string? RecurringName = null);
}
