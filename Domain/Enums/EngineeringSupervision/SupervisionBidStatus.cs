namespace Domain.Enums.EngineeringSupervision
{
    public enum SupervisionBidStatus
    {
        Received = 1,           // استُلم مغلقاً
        Qualified = 2,          // مؤهل بالوثائق
        Excluded = 3,           // مستبعد بالوثائق، ومغلفه المالي يُعاد مغلقاً
        TechnicallyPassed = 4,  // ناجح فنياً
        TechnicallyFailed = 5,  // راسب فنياً، ومغلفه المالي يُعاد مغلقاً
        Awarded = 6,            // مرسى عليه (واحد لكل عملية)
        Reserve = 7,            // الاحتياط إن اعتذر الفائز
        NotAwarded = 8,         // غير فائز
        Withdrawn = 9           // انسحب: قبل انتهاء الاستلام، أو بعد الترسية عليه
    }
}
