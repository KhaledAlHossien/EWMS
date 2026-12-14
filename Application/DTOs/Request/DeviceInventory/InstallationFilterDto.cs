namespace Application.DTOs.Request.DeviceInventory
{
    /// <summary>بحث التركيبات (في الخادم، مقسّم صفحات)</summary>
    public class InstallationFilterDto
    {
        /// <summary>يحتوي في: IP، الجهاز، الموديل، الرقم التسلسلي، المستخدم، الموقع، مكان التركيب، MAC، الملاحظات</summary>
        public string? Q { get; set; }
        public string? GovernorateCode { get; set; }
        public int? SiteId { get; set; }
        public int? DeviceId { get; set; }
        public int? Status { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }
}
