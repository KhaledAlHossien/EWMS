using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>بطاقة تقييم المقاول في عقد. المجموع والنسبة والتصنيف تُحسب من العلامات</summary>
    public class SupervisionEvaluation
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>من قيّم في الموقع: مهندس الموقع والمهندس المشرف (المشرف العام يوقّع إلكترونياً)</summary>
        public string? SiteEngineerName { get; set; }
        public string? SupervisingEngineerName { get; set; }
        public SupervisionEvaluationRecommendation Recommendation { get; set; }

        public List<SupervisionEvaluationScore> Scores { get; set; } = [];
    }
}
