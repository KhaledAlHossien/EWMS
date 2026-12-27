namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>
    /// نتيجة التحقق كما في P_03. القيمتان 2 «مطابق مع ملاحظات» و4 «عدم مطابقة جسيمة» محجوزتان لتقرير لجنة الجودة PC_02_02
    /// (المرحلة 3).
    /// </summary>
    public enum SupervisionCheckResult
    {
        Conforming = 1,      // مطابق
        NonConforming = 3,   // غير مطابق
        NeedsTest = 5        // يلزم فحص
    }
}
