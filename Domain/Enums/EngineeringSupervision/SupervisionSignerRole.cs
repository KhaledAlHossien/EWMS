namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>المنصب الذي يُوقَّع به. الأقسام السبعة هي أصحاب المخالصات في محضر الاستلام المؤقت PC_01_02. القيم لا يُعاد ترقيمها</summary>
    public enum SupervisionSignerRole
    {
        BranchHead = 1,            // رئيس فرع الإشراف الهندسي
        ProjectManagement = 2,     // إدارة المشاريع
        QualityControl = 3,        // ضبط الجودة
        SurveyAndQuantities = 4,   // المساحة والكميات
        PricingAndStandards = 5,   // التسعير والمقاييس
        Warehouses = 6,            // المستودعات
        Finance = 7,               // المالية
        Contracts = 8              // العقود
    }
}
