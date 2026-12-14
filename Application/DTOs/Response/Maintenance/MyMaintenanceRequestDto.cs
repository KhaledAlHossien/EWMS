namespace Application.DTOs.Response.Maintenance
{
    /// <summary>طلب صيانة كما يراه العميل الموظف («أجهزتي في الصيانة») — بلا بيانات داخلية</summary>
    public class MyMaintenanceRequestDto
    {
        public int Id { get; set; }
        public string Number { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public string DeviceTypeName { get; set; } = string.Empty;
        public string DeviceCompanyName { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string DamageTypeName { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public string StatusColor { get; set; } = string.Empty;
        public string TechnicianName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
    }
}
