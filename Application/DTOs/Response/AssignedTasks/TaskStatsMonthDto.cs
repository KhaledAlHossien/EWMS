namespace Application.DTOs.Response.AssignedTasks
{
    public class TaskStatsMonthDto
    {
        public string Month { get; set; } = string.Empty;   // yyyy-MM
        public int Created { get; set; }
        public int Done { get; set; }
    }
}
