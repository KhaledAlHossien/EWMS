namespace Application.DTOs.Response.Maintenance
{
    // ==================== الإحصائيات ====================
    public class MaintenanceCountDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Color { get; set; }
        public int Count { get; set; }
    }
}
