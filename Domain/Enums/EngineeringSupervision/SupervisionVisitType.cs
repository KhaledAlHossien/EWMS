namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>نوع الزيارة كما في النموذج P_03. القيمة 4 محجوزة لتقرير لجنة الجودة PC_02_02 (المرحلة 3)</summary>
    public enum SupervisionVisitType
    {
        Periodic = 1,    // دورية
        Final = 2,       // نهائية
        Emergency = 3    // طارئة
    }
}
