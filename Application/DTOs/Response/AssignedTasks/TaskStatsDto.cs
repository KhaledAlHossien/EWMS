namespace Application.DTOs.Response.AssignedTasks
{
    public class TaskStatsDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int Total { get; set; }
        public int Open { get; set; }
        public int InReview { get; set; }
        public int Done { get; set; }
        /// <summary>مفتوحة تجاوزت موعدها الآن</summary>
        public int Overdue { get; set; }
        public double? OnTimeRate { get; set; }
        public double? AvgDays { get; set; }
        /// <summary>مهام أعادها المُسنِد مرة أو أكثر من المراجعة</summary>
        public int ReturnedTasks { get; set; }
        public List<TaskStatsGroupDto> ByTarget { get; set; } = [];
        public List<TaskStatsMonthDto> ByMonth { get; set; } = [];
    }
}
