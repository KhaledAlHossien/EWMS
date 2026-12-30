using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>تفاصيل محضري الاستلام، وخطوات الاستلام في العقد (رؤوس الوثائق في ISupervisionDocumentService)</summary>
    public interface ISupervisionAcceptanceService
    {
        /// <summary>بأرقام وثائقها، بلا رؤوس</summary>
        Task<Dictionary<int, SupervisionAcceptanceDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
        /// <summary>قرار تشكيل اللجنة الذي يُبنى عليه محضر العقد: المؤرشف، وإلا ما ينتظر التواقيع، وإلا المسودة؛ والأحدث منها</summary>
        Task<int?> GetCommitteeAsync(int contractId, SupervisionDocumentKind committee);
        Task<bool> IsCommitteeAsync(int documentId, int contractId, SupervisionDocumentKind committee);
        /// <summary>يوم الكشف في محضر الاستلام المؤقت المعمول به للعقد</summary>
        Task<DateTime?> GetProvisionalDateAsync(int contractId);
        /// <summary>يوم الكشف في كل من محضري الاستلام المعمول بهما للعقد (بلا مفتاح = لم يُستلم)</summary>
        Task<Dictionary<SupervisionDocumentKind, DateTime>> GetAcceptedDatesAsync(int contractId);
        /// <summary>وثائق العقد غير الملغاة من هذه الأنواع، من الأقدم</summary>
        Task<List<SupervisionProgressRow>> GetProgressAsync(int contractId, IReadOnlyCollection<SupervisionDocumentKind> kinds);
        /// <summary>وثائق العقد بكل أنواعها التي لم تُؤرشف ولم تُلغَ</summary>
        Task<List<SupervisionDependantRow>> GetUnarchivedAsync(int contractId, int exceptId);
    }
}
