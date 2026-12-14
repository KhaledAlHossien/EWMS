namespace Application.DTOs.Response.AssignedTasks
{
    public class TaskRecurrenceDto
    {
        public int Id { get; set; }
        public int TemplateId { get; set; }
        public string TemplateName { get; set; } = string.Empty;
        public string TaskTitle { get; set; } = string.Empty;
        public string TargetType { get; set; } = string.Empty;
        public string TargetTypeAr { get; set; } = string.Empty;
        public int TargetId { get; set; }
        public string TargetName { get; set; } = string.Empty;
        public int Frequency { get; set; }
        public string ScheduleAr { get; set; } = string.Empty;
        public int? DayOfWeek { get; set; }
        public int? DayOfMonth { get; set; }
        public int? DueAfterDays { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime? NextRunDate { get; set; }
        public DateTime? LastRunAt { get; set; }
        public int? LastTaskId { get; set; }
        public string? LastError { get; set; }
    }
}
