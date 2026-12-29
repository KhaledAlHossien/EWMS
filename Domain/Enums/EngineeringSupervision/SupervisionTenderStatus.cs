namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>أين وصلت عملية التعاقد. الترتيب ترتيب حدوثها، ويتخطى كل مسار ما ليس منه</summary>
    public enum SupervisionTenderStatus
    {
        Draft = 1,                 // مسودة طلب
        Approved = 2,              // اعتمده آمر الصرف للإعلان
        Receiving = 3,             // أُعلن عنها وتُستلم العروض
        DocumentsOpening = 4,      // فتح مغلف الوثائق والتأهيل (المساران 2 و3)
        TechnicalEvaluation = 5,   // التقييم الفني (المسار 3)
        ObjectionPeriod = 6,       // مهلة الاعتراض قبل فتح المالي (المسار 3، إن فُعّلت في الإعدادات)
        FinancialOpening = 7,      // فتح المالي والتنسيب
        Awarded = 8,               // مرساة: اعتُمد كتابها ولم يُوقّع العقد
        Contracted = 9,            // وُقّع عقدها
        Failed = 10,               // فاشلة بسبب مسجَّل
        Cancelled = 11             // ملغاة بسبب مسجَّل
    }
}
