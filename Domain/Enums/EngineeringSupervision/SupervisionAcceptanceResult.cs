namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>قرار لجنة الاستلام. «مرفوض» محضر يُؤرشف ولا يغيّر حالة العقد: تعود اللجنة إلى كشف آخر بمحضر جديد</summary>
    public enum SupervisionAcceptanceResult
    {
        Accepted = 1,            // مقبول
        AcceptedWithNotes = 2,   // مقبول بملاحظات
        Rejected = 3             // مرفوض
    }
}
