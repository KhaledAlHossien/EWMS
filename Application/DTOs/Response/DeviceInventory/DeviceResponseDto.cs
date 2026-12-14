namespace Application.DTOs.Response.DeviceInventory
{
    public class DeviceResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public int InstallationsCount { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
