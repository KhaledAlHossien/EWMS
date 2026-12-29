using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>بطاقتا التحقق: متطلبات المقاول على العرض، وما قبل التوقيع على العقد</summary>
    public interface ISupervisionChecklistService
    {
        /// <summary>بنود البطاقة المعمول بها، وما أُجيب منها قبل إيقافه</summary>
        Task<List<SupervisionChecklistAnswerDto>> GetForBidAsync(int bidId);
        Task<List<SupervisionChecklistAnswerDto>> GetForContractAsync(int contractId);
        Task<HashSet<int>> GetActiveItemIdsAsync(SupervisionChecklist list);
        /// <summary>يحمّل إجابات العقد المتتبَّع</summary>
        Task LoadAnswersAsync(SupervisionContract contract);
    }
}
