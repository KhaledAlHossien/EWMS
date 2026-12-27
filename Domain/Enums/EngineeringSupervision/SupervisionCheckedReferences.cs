namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>المراجع التي تحقّق منها تقرير ضبط الجودة PC_02_02 (تُجمع في رقم واحد)</summary>
    [Flags]
    public enum SupervisionCheckedReferences
    {
        None = 0,
        ContractAndAnnexes = 1,   // العقد وملحقاته
        DrawingsAndSpecs = 2,     // المخططات والمواصفات المعتمدة
        Boq = 4,                  // جدول الكميات
        MaterialApprovals = 8     // اعتمادات المواد وعينات التنفيذ
    }
}
