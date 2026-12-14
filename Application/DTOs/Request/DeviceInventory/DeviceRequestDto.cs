namespace Application.DTOs.Request.DeviceInventory
{
    public class DeviceRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
