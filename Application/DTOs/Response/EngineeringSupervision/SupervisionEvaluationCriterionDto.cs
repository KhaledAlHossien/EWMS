namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionEvaluationCriterionDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        /// <summary>null = لم يُقيَّم بعد</summary>
        public int? Score { get; set; }
    }
}
