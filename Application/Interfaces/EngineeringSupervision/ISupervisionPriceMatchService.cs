using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>تفاصيل مطابقات الكشوف (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionPriceMatchService
    {
        /// <summary>متتبَّعة ببنودها وتقرير كمياتها</summary>
        Task<SupervisionPriceMatch?> GetWithLinesAsync(int documentId);
        /// <summary>بأرقام وثائقها وخلاصتها كما حُفظت، بلا رؤوس ولا بنود</summary>
        Task<Dictionary<int, SupervisionPriceMatchDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
        /// <summary>بنودها كما حُفظت بترتيب العقد (الفرق وقيمته يحسبهما المعالج)</summary>
        Task<List<SupervisionPriceMatchLineDto>> GetLinesAsync(int documentId);
    }
}
