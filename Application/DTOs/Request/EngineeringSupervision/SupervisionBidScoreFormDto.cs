namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionBidScoreFormDto
    {
        public int CriterionId { get; set; }
        public decimal Score { get; set; }
        public string? Note { get; set; }
    }
}
