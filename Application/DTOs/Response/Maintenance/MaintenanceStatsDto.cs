namespace Application.DTOs.Response.Maintenance
{
    public class MaintenanceStatsDto
    {
        public int TotalRequests { get; set; }
        public int RequestsThisMonth { get; set; }
        public int TotalTasks { get; set; }
        public int TasksThisMonth { get; set; }

        /// <summary>متوسط المدة بين تاريخ البدء وتاريخ الإنجاز بالساعات (للطلبات التي لها التاريخان)</summary>
        public double? AverageRepairHours { get; set; }

        public List<MaintenanceCountDto> ByStatus { get; set; } = [];
        public List<MaintenanceCountDto> ByTechnician { get; set; } = [];
        public List<MaintenanceCountDto> ByDamageType { get; set; } = [];
        public List<MaintenanceCountDto> ByDeviceType { get; set; } = [];
        public List<MaintenanceCountDto> ByCompany { get; set; } = [];
        public List<MaintenanceCountDto> TasksByUser { get; set; } = [];

        /// <summary>آخر 6 أشهر (الأقدم أولاً)</summary>
        public List<MaintenanceMonthDto> Monthly { get; set; } = [];
    }
}
