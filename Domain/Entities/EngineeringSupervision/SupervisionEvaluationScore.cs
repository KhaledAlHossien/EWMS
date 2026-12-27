namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>علامة بند في بطاقة التقييم: من 1 إلى 5</summary>
    public class SupervisionEvaluationScore
    {
        public int EvaluationId { get; set; }
        public SupervisionEvaluation Evaluation { get; set; } = null!;
        public int CriterionId { get; set; }
        public SupervisionEvaluationCriterion Criterion { get; set; } = null!;

        public int Score { get; set; }
    }
}
