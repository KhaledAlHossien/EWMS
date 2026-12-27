using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>تفاصيل بطاقات التقييم (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionEvaluationService
    {
        /// <summary>متتبَّعة بعلاماتها</summary>
        Task<SupervisionEvaluation?> GetWithScoresAsync(int documentId);
        /// <summary>بأرقام وثائقها، بلا رؤوس ولا محاور. CriteriaCount = ما قُيِّم وما بقي من بنود البطاقة المعمول بها</summary>
        Task<Dictionary<int, SupervisionEvaluationDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
        /// <summary>بنود البطاقة المعمول بها بترتيبها، ومعها ما قُيِّم في بطاقة <paramref name="documentId"/> وعلامته</summary>
        Task<List<SupervisionCriterionRow>> GetCriteriaAsync(int? documentId = null);
        /// <summary>البطاقات المؤرشفة لهؤلاء المقاولين في كل عقودهم، من الأقدم</summary>
        Task<List<SupervisionRatingRow>> GetRatingsAsync(IReadOnlyCollection<int> contractorIds);
    }
}
