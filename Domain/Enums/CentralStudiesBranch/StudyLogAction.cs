namespace Domain.Enums.CentralStudiesBranch
{
    public enum StudyLogAction
    {
        Created = 1,
        Edited = 2,
        Submitted = 3,   // أُرسل للاعتماد
        Approved = 4,    // توقيع بالموافقة أو اعتماد نهائي
        Rejected = 5,
        Cancelled = 6,
        Closed = 7,      // إغلاق مرحلة
        Deleted = 8,
        Reopened = 9,    // إعادة فتح مرحلة
        Reactivated = 10,
        Downloaded = 11  // تنزيل مضغوط لمخططات المشروع (2026-12-10)
    }
}
