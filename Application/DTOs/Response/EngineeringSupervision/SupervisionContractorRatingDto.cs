namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>تقييم المقاول من بطاقاته المؤرشفة في كل عقوده</summary>
    public class SupervisionContractorRatingDto
    {
        public int Count { get; set; }
        /// <summary>متوسط نسب البطاقات وتصنيفه</summary>
        public decimal AveragePercent { get; set; }
        public int AverageGrade { get; set; }
        public string AverageGradeName { get; set; } = string.Empty;
        /// <summary>آخر بطاقة بتاريخها</summary>
        public DateTime LastDate { get; set; }
        public decimal LastPercent { get; set; }
        public int LastGrade { get; set; }
        public string LastGradeName { get; set; } = string.Empty;
        public int LastRecommendation { get; set; }
        public string LastRecommendationName { get; set; } = string.Empty;
    }
}
