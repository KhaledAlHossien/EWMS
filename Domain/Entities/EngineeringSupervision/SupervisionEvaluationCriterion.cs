namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>بند في بطاقة تقييم المقاول (29 بنداً في عشرة محاور، من بطاقتهم). بند موقوف يبقى في التقييمات السابقة</summary>
    public class SupervisionEvaluationCriterion
    {
        public int Id { get; set; }

        public int AxisNumber { get; set; }
        public string AxisTitle { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
    }
}
