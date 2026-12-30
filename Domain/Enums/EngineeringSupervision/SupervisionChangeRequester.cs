namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>من طلب أمر التغيير</summary>
    public enum SupervisionChangeRequester
    {
        Owner = 1,          // الجهة المالكة
        Contractor = 2,     // المقاول
        Supervision = 3     // جهاز الإشراف
    }
}
