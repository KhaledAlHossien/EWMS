namespace Application.DTOs.Response.Maintenance
{
    public class DeviceCostDto
    {
        public int DeviceMaintenanceId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public string DeviceTypeName { get; set; } = string.Empty;
        public int RequestsCount { get; set; }
        public decimal Cost { get; set; }
    }
}
