namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>تصنيف المقاول من نسبته في بطاقة التقييم. يُحسب ولا يُخزَّن</summary>
    public enum SupervisionEvaluationGrade
    {
        /// <summary>ممتاز: 90% فأكثر</summary>
        Excellent = 1,
        /// <summary>جيد جداً: 80% فأكثر</summary>
        VeryGood = 2,
        /// <summary>جيد: 70% فأكثر</summary>
        Good = 3,
        /// <summary>مقبول: 60% فأكثر</summary>
        Acceptable = 4,
        /// <summary>ضعيف: دون 60%</summary>
        Weak = 5
    }
}
