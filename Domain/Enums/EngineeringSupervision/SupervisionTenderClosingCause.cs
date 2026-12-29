namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>تصنيف سبب فشل عملية التعاقد أو إلغائها للإحصاء؛ ونصّه الكامل في ClosingReason</summary>
    public enum SupervisionTenderClosingCause
    {
        NoBids = 1,          // لم يصل عرض
        SingleBid = 2,       // عرض وحيد
        AllExcluded = 3,     // لم يبقَ عرض ينافس بعد الوثائق أو الفني
        PricesTooHigh = 4,   // الأسعار أعلى من المقبول: يختاره المستخدم، ولا يستنتجه النظام (يكشف التقدير والسعر السري)
        NotNeeded = 5,       // المصلحة العامة أو انتفاء الحاجة
        Other = 6
    }
}
