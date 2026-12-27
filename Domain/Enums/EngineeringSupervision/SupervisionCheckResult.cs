namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>نتيجة التحقق: 1 و3 و5 في الزيارة P_03، و1 إلى 4 في تقرير لجنة الجودة PC_02_02</summary>
    public enum SupervisionCheckResult
    {
        Conforming = 1,             // مطابق
        ConformingWithNotes = 2,    // مطابق مع ملاحظات
        NonConforming = 3,          // غير مطابق (وفي تقرير الجودة: جزئياً)
        SevereNonConformity = 4,    // عدم مطابقة جسيمة أو حرجة
        NeedsTest = 5               // يلزم فحص
    }
}
