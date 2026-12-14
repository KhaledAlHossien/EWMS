namespace Application.Interfaces.DeviceInventory
{
    /// <summary>تشفير كلمات سر الأجهزة (AES-GCM بمفتاح الإعدادات DeviceInventory:PasswordKey)</summary>
    public interface IDevicePasswordProtector
    {
        string Protect(string plain);
        /// <summary>يفك المشفّرة، ويعيد النص القديم غير المشفّر كما هو (قبل الترحيل)</summary>
        string Unprotect(string stored);
        bool IsProtected(string stored);
    }
}
