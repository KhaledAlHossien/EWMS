using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>تفاصيل تقارير مطابقة المواد (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionMaterialService
    {
        /// <summary>متتبَّع بمواده بترتيبها</summary>
        Task<SupervisionMaterialReport?> GetWithLinesAsync(int documentId);
        /// <summary>تفاصيل تقارير بأرقامها، بلا رؤوس ولا مواد</summary>
        Task<Dictionary<int, SupervisionMaterialReportDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
        Task<List<SupervisionMaterialLineDto>> GetLinesAsync(int documentId);
    }
}
