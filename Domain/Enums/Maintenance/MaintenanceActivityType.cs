namespace Domain.Enums.Maintenance
{
    public enum MaintenanceActivityType
    {
        Created = 1,        // تسجيل الطلب
        StatusChanged = 2,  // تغيير الحالة
        Reassigned = 3,     // نقل الطلب إلى فني آخر
        Edited = 4,         // تعديل بيانات الطلب
        TransferRequested = 5, // طلب الفني تحويل الطلب إلى موظف آخر
        TransferRejected = 6,  // رفض رئيس القسم طلب التحويل (القبول يُسجَّل Reassigned)
        PartIssued = 7,        // صُرفت قطعة غيار على الطلب
        PartReturned = 8       // أُعيدت قطعة من الطلب إلى المخزون
    }
}
