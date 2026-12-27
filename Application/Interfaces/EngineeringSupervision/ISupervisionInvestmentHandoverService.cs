using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>تفاصيل محاضر التسليم للاستثمار (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionInvestmentHandoverService
    {
        /// <summary>بأرقام وثائقها، بلا رؤوس</summary>
        Task<Dictionary<int, SupervisionInvestmentHandoverDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
    }
}
