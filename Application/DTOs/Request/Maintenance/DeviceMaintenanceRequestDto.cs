namespace Application.DTOs.Request.Maintenance
{
    // ==================== جهاز الصيانة ====================
    public class DeviceMaintenanceRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DeviceTypeId { get; set; }
        public int DeviceCompanyId { get; set; }
    }
}
