namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>محور في بطاقة التقييم ببنوده ومجموعه</summary>
    public class SupervisionEvaluationAxisDto
    {
        public int Number { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Total { get; set; }
        public int MaxTotal { get; set; }
        public List<SupervisionEvaluationCriterionDto> Criteria { get; set; } = [];
    }
}
