namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>الخطوة التي تقف عندها معاملة التعاقد (تُحسب ولا تُخزَّن)، بترتيب حدوثها</summary>
    public enum SupervisionWaitingStep
    {
        Approval = 1,            // اعتماد الطلب
        Announcement = 2,        // الإعلان
        Opening = 3,             // انتهى التقديم ولم تُفتح العروض
        Evaluation = 4,          // تقييم العروض أو إدخال أسعارها ومحضر الجلسة
        Complaints = 5,          // البت في التظلمات
        FinancialOpening = 6,    // انتهت مهلة الاعتراض ولم يُفتح المالي
        Award = 7,               // كتاب الترسية بعد المحضر المالي
        Notice = 8,              // إخطار الفائز
        ContractCreation = 9,    // إنشاء العقد من الترسية
        ContractSigning = 10,    // توقيع العقد
        Certification = 11,      // تصديق العقد
        Commencement = 12,       // أمر المباشرة
        Preparation = 13,        // وثيقة عند من أعدّها: مسودة أو مرفوضة أو تنقصها صورتها الموقّعة
        Signature = 14,          // وثيقة تنتظر توقيعاً
        Completion = 15          // طلب ناقص عند من أعدّه: قبل الاعتماد في الترتيب، ورقمه بعد غيره لأنه أُضيف بعدها
    }
}
