namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>نتيجة التحقق من ملاحظة سابقة كما في P_03</summary>
    public enum SupervisionFollowUpResult
    {
        Closed = 1,      // مغلقة
        Continues = 2    // متابعة مطلوبة: تُرحَّل بمرجعها نفسه
    }
}
