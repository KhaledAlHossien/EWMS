namespace Domain.Enums.DeviceInventory
{
    /// <summary>حالة التركيب: «أُزيل» يُبقي السجل بعد فك الجهاز (الحذف لأخطاء الإدخال فقط)</summary>
    public enum InstallationStatus
    {
        Active = 1,   // يعمل
        Faulty = 2,   // معطّل
        Removed = 3   // أُزيل
    }
}
