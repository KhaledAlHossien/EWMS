namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>بطاقة تقييم مقاول: رأس الوثيقة ونتيجتها، وفي التفاصيل علامات بنودها</summary>
    public class SupervisionEvaluationDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        public string? SiteEngineerName { get; set; }
        public string? SupervisingEngineerName { get; set; }
        public int Recommendation { get; set; }
        public string RecommendationName { get; set; } = string.Empty;

        /// <summary>بنود البطاقة وما قُيِّم منها</summary>
        public int CriteriaCount { get; set; }
        public int ScoredCount { get; set; }
        /// <summary>مجموع العلامات من maxTotal (خمس لكل بند)</summary>
        public int Total { get; set; }
        public int MaxTotal { get; set; }
        /// <summary>النسبة والتصنيف؛ null حتى تُقيَّم البنود كلها</summary>
        public decimal? Percent { get; set; }
        public int? Grade { get; set; }
        public string? GradeName { get; set; }

        /// <summary>في التفاصيل فقط</summary>
        public List<SupervisionEvaluationAxisDto> Axes { get; set; } = [];
    }
}
