namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionEvaluationScoreFormDto
    {
        public int CriterionId { get; set; }
        /// <summary>1 ضعيف … 5 ممتاز</summary>
        public int Score { get; set; }
    }
}
