namespace Domain.Enums.DeviceInventory
{
    public enum DeviceInventoryAction
    {
        Created = 1,
        Updated = 2,
        Deleted = 3,
        PasswordRevealed = 4,   // إظهار كلمة السر على الشاشة
        PasswordCopied = 5,     // نسخ كلمة السر
        Verified = 6,           // «تحققت اليوم» من بيانات التركيب
        Imported = 7            // أُضيف من ملف Excel
    }
}
