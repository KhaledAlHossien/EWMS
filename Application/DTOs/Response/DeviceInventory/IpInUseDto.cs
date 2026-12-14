namespace Application.DTOs.Response.DeviceInventory
{
    /// <summary>تركيب آخر يستخدم نفس الـ IP في الموقع (تنبيه النموذج أثناء الكتابة)</summary>
    public class IpInUseDto
    {
        public int Id { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string InstallLocation { get; set; } = string.Empty;
    }
}
