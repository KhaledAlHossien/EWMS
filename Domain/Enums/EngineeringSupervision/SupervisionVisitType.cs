namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>نوع الزيارة: الثلاثة الأولى في النموذج P_03، والرابع كشف لجنة الجودة في تقريرها PC_02_02</summary>
    public enum SupervisionVisitType
    {
        Periodic = 1,    // دورية
        Final = 2,       // نهائية
        Emergency = 3,   // طارئة
        Quality = 4      // كشف لجنة الجودة
    }
}
