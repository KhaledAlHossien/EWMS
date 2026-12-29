namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionTenderCriterionDto
    {
        /// <summary>0 في القيم الافتراضية</summary>
        public int Id { get; set; }
        public int Phase { get; set; }
        public string PhaseName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public decimal MaxScore { get; set; }
        public bool IsMandatory { get; set; }
    }
}
