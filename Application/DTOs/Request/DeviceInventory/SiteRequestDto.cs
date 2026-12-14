namespace Application.DTOs.Request.DeviceInventory
{
    // ==================== توثيق الأجهزة (JSON — نفس الـ DTO للإضافة والتعديل) ====================
    // RowVersion: يُعاد كما وصل في الاستجابة عند التعديل؛ إن تغيّر السجل منذ فتحه يُرفض الحفظ برسالة واضحة.

    public class SiteRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string ContactName { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public string ResponsibleParty { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
