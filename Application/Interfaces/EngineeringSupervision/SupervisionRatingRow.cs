using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>نتيجة بطاقة تقييم مؤرشفة لمقاول</summary>
    public sealed record SupervisionRatingRow(int ContractorId, DateTime Date, SupervisionEvaluationRecommendation Recommendation, int Total, int Criteria);
}
