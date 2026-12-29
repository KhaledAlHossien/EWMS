using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>كتب اعتماد الترسية (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionTenderAwardService
    {
        Task<Dictionary<int, SupervisionTenderAwardDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
        /// <summary>محضر الجلسة المالية المؤرشف للعملية؛ null = لم يُعتمد بعد</summary>
        Task<SupervisionTenderSession?> GetFinancialSessionAsync(int tenderId);
        /// <summary>كتاب الترسية المؤرشف الذي ما زال عرضه مرسى عليه؛ null = لا ترسية قائمة</summary>
        Task<SupervisionTenderAward?> GetCurrentAsync(int tenderId);
    }
}
