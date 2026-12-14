namespace Application.DTOs.Response.AssignedTasks
{
    /// <summary>رابط مهمة بسجل؛ إن لم يحق للمستخدم عرض السجل يأتي Available=false بلا بياناته</summary>
    public class TaskLinkDto
    {
        public int Id { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public string EntityTypeAr { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public string Label { get; set; } = string.Empty;
        public bool Available { get; set; }
        public bool CanRemove { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
    }
}
