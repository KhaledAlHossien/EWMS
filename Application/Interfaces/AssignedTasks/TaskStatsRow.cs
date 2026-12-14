using Domain.Enums.AssignedTasks;

namespace Application.Interfaces.AssignedTasks
{
    /// <summary>سطر مختصر لإحصائيات المهام (بلا تحميل الأنشطة والمرفقات)</summary>
    public sealed record TaskStatsRow(
        int Id, AssignedTaskStatus Status, DateTime? DueDate, DateTime CreatedAt, DateTime? CompletedAt,
        int ReturnCount, AssignedTaskTargetType TargetType, int TargetKey, string TargetName);
}
