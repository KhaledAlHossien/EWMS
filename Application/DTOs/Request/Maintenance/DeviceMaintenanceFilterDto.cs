namespace Application.DTOs.Request.Maintenance
{
    /// <summary>
    /// بحث أجهزة الصيانة — كل الحقول اختيارية وتُجمع بـ AND.
    /// SerialNumber/Model: "يبدأ بـ" (يستفيد من الفهرس)، Name: "يحتوي".
    /// </summary>
    public class DeviceMaintenanceFilterDto
    {
        public string? SerialNumber { get; set; }
        public string? Model { get; set; }
        public string? Name { get; set; }
        public int? DeviceTypeId { get; set; }
        public int? DeviceCompanyId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
