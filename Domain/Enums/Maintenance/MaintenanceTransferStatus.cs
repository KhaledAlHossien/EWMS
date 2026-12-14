namespace Domain.Enums.Maintenance
{
    public enum MaintenanceTransferStatus
    {
        Pending = 1,   // بانتظار قرار رئيس القسم
        Approved = 2,  // قُبل ونُقل الطلب
        Rejected = 3,  // رُفض
        Closed = 4     // أُغلق تلقائياً: نُقل الطلب مباشرة (Assign/{id}) قبل البت فيه
    }
}
