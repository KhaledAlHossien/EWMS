namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>معيار من معايير العملية وعلامة العرض فيه (null = لم يُقيَّم)</summary>
    public class SupervisionBidScoreDto
    {
        public int CriterionId { get; set; }
        public int Phase { get; set; }
        public string PhaseName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public decimal MaxScore { get; set; }
        public bool IsMandatory { get; set; }
        public decimal? Score { get; set; }
        public string? Note { get; set; }
    }
}
