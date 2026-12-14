namespace Application.DTOs.Response.Maintenance
{
    public class DeviceMaintenanceResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DeviceTypeId { get; set; }
        public string DeviceTypeName { get; set; } = string.Empty;
        public int DeviceCompanyId { get; set; }
        public string DeviceCompanyName { get; set; } = string.Empty;
    }
}
