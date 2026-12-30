namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>مخالفة المقاول التي يُنذَر بها (أنواع الدليل الأربعة)</summary>
    public enum SupervisionWarningReason
    {
        ExecutionDelay = 1,      // التأخر في برامج التوريد والتنفيذ
        Specifications = 2,      // عدم مطابقة المواصفات الفنية
        Documents = 3,           // التقصير في تقديم الوثائق التعاقدية
        GuaranteeExtension = 4   // التأخر في تمديد الضمانات المصرفية
    }
}
