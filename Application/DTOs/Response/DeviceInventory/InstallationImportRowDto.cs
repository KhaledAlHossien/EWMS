namespace Application.DTOs.Response.DeviceInventory
{
    public class InstallationImportRowDto
    {
        /// <summary>رقم السطر في الملف</summary>
        public int Row { get; set; }
        public bool Ok { get; set; }
        public string Site { get; set; } = string.Empty;
        public string Device { get; set; } = string.Empty;
        public string Ip { get; set; } = string.Empty;
        /// <summary>سبب الرفض، أو تنبيه (مثل تكرار الـ IP) للسطر الصالح</summary>
        public string Message { get; set; } = string.Empty;
    }
}
