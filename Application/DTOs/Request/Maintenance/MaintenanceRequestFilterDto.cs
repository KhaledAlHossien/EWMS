namespace Application.DTOs.Request.Maintenance
{
    /// <summary>
    /// بحث طلبات الصيانة — كل الحقول اختيارية وتُجمع بـ AND.
    /// SerialNumber/Model: "يبدأ بـ" على جهاز الطلب (يستفيد من فهرس DeviceMaintenances)، ClientName: "يحتوي".
    /// DeviceMaintenanceId: كل طلبات جهاز واحد (سجل إصلاحاته).
    /// </summary>
    public class MaintenanceRequestFilterDto
    {
        public int? DeviceMaintenanceId { get; set; }
        public string? SerialNumber { get; set; }
        public string? Model { get; set; }
        public string? ClientName { get; set; }
        public int? DeviceCompanyId { get; set; }
        public int? TechnicianId { get; set; }
        public int? DeviceTypeId { get; set; }
        public int? DamageTypeId { get; set; }
        public int? StatusId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
