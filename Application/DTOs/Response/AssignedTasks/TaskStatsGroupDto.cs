namespace Application.DTOs.Response.AssignedTasks
{
    public class TaskStatsGroupDto
    {
        public string TargetType { get; set; } = string.Empty;
        public string TargetTypeAr { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Total { get; set; }
        public int Done { get; set; }
        public int Open { get; set; }
        public int Overdue { get; set; }
        /// <summary>نسبة المنجزة في موعدها من المنجزة ذات الموعد (%)، أو null</summary>
        public double? OnTimeRate { get; set; }
        public double? AvgDays { get; set; }
        public int Returned { get; set; }
    }
}
