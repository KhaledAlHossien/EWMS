namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>توصية بطاقة تقييم المقاول</summary>
    public enum SupervisionEvaluationRecommendation
    {
        Continue = 1,              // الاستمرار دون تحفظ
        ContinueWithWarning = 2,   // الاستمرار مع إنذار
        ReduceWorks = 3,           // تقليص حجم الأعمال
        StopContracting = 4        // إيقاف التعاقد
    }
}
