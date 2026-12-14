namespace Application.DTOs.Response.Maintenance
{
    public class MaintenanceRequestStatusResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int Stage { get; set; }
    }
}
