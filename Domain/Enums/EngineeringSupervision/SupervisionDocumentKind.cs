namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>
    /// نوع الوثيقة = نموذجها الورقي. القيم لا يُعاد ترقيمها، والمحجوز منها ينتظر نموذجه: 6 الكشف المالي ST_01.
    /// </summary>
    public enum SupervisionDocumentKind
    {
        ExecutionCommittee = 1,   // P_01 قرار تشكيل لجنة التنفيذ
        SiteReceipt = 2,          // P_02_01 استلام الموقع من الجهة المالكة
        Commencement = 3,         // P_02_02 تسليم الموقع للمقاول وأمر المباشرة
        FieldVisit = 4,           // P_03 تقرير زيارة ميدانية
        QuantityReport = 5,       // P_04 محضر حصر الكميات
        MaterialReport = 7,       // P_05 مطابقة مواد المستودع
        EndOfWorks = 8,           // P_06 كتاب انتهاء الأعمال
        AreaBook = 9,             // F_01 دفتر المساحة (أرشفة: لا نموذج له بعد)
        DailyReport = 10,         // التقرير اليومي (أرشفة)
        MeetingMinutes = 11,      // محضر اجتماع (أرشفة)
        OtherPaper = 12,          // كتاب أو وثيقة أخرى (أرشفة)

        ChangeOrder = 20,             // أمر تغيير: كميات وبنود جديدة، ومدة أو أيام مبررة
        ContractAnnex = 21,           // ملحق عقد يصدر عن أمر تغيير معتمد
        ContractorWarning = 22,       // إنذار مقاول
        PenaltyLetter = 23,           // كتاب غرامة التأخير
        ContractorEvaluation = 24,    // بطاقة تقييم المقاول

        ProvisionalCommittee = 40,    // PC_01_01 قرار تشكيل لجنة الاستلام المؤقت
        QualityReport = 41,           // PC_02_02 تقرير لجنة الجودة
        QuantitySurvey = 42,          // PC_03_02 الحصر الفعلي من قسم المساحة والكميات
        PriceMatch = 43,              // PC_04_01 مطابقة الكميات المعتمدة مع الكشوف
        MaterialMatch = 44,           // PC_04_02 مطابقة مواد المستودع
        ProvisionalAcceptance = 45,   // PC_01_02 محضر الاستلام المؤقت ومخالصات الأقسام
        InvestmentHandover = 46,      // PC_05 تسليم أعمال جاهزة للاستثمار
        FinalCommittee = 47,          // قرار تشكيل لجنة الاستلام النهائي
        FinalAcceptance = 48,         // PC_06_02 محضر الاستلام النهائي

        // وثائق التعاقد: قرارا اللجنتين لكل عمليات الفرع (بلا مشروع)، وما بعدهما لعملية بعينها
        TechnicalOpeningCommittee = 60,   // قرار تشكيل لجنة الفض الفنية
        FinancialOpeningCommittee = 61,   // قرار تشكيل لجنة الفض المالية
        TenderSession = 62,               // محضر جلسة فض العروض
        TenderAward = 63,                 // كتاب اعتماد الترسية
        AwardNotice = 64                  // إخطار بالترسية
    }
}
