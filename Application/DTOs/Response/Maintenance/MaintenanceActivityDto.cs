namespace Application.DTOs.Response.Maintenance
{
    public class MaintenanceActivityDto
    {
        public int Id { get; set; }
        public int Type { get; set; }
        public string Text { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
