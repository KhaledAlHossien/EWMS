namespace Domain.Enums.EngineeringSupervision
{
    public enum SupervisionLogAction
    {
        Created = 1,
        Edited = 2,
        Submitted = 3,           // أُرسلت الوثيقة للتوقيع
        Approved = 4,            // توقيع بالموافقة (وفي العقد: التوقيع والتصديق)
        Rejected = 5,            // توقيع بالرفض
        Cancelled = 6,
        Closed = 7,              // إغلاق (وفي العقد: الفسخ)
        Deleted = 8,
        Imported = 9,            // استيراد من Excel
        GuaranteeDecided = 10,   // إفراج عن كفالة أو مصادرتها
        StatusChanged = 11,      // تغيير حالة مشروع أو مقاول، أو إعادة وثيقة إلى مسودة، بسببه
        Archived = 12            // أرشفة وثيقة موقّعة
    }
}
