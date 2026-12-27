using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>تفاصيل كتب الغرامات (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionPenaltyService
    {
        /// <summary>بأرقام وثائقها، بلا رؤوس</summary>
        Task<Dictionary<int, SupervisionPenaltyDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
    }
}
