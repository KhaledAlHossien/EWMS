namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>قرار الموقّع إلكترونياً</summary>
    public enum SupervisionApprovalDecision
    {
        Pending = 1,             // بانتظار توقيعه
        Approved = 2,            // موافق
        ApprovedWithNotes = 3,   // موافق بملاحظات
        Rejected = 4             // مرفوض بسبب: تعود الوثيقة إلى معدّها
    }
}
