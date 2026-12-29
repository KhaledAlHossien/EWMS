using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>سجل المقاولين المشترك. القوائم إسقاطات مباشرة، والأسماء والأعلام يضعها المعالج</summary>
    public interface ISupervisionContractorService
    {
        Task<SupervisionContractor?> GetByIdAsync(int id);
        Task<SupervisionContractorDto?> GetDtoAsync(int id);
        Task<(List<SupervisionContractorDto> Items, int Total)> SearchAsync(SupervisionContractorFilterDto filter, int page, int pageSize);
        /// <summary>قائمة الاختيار: بلا بيانات شخصية، أول <paramref name="limit"/> بالاسم</summary>
        Task<List<SupervisionContractorBriefDto>> GetBriefAsync(string? search, int limit);
        /// <summary>اسم مقاول آخر له الرقم الوطني نفسه، وآخر له السجل التجاري نفسه (null = لا تكرار)</summary>
        Task<(string? ByNationalId, string? ByRegister)> FindDuplicatesAsync(string? nationalId, string? commercialRegister, int? excludeId = null);
        /// <summary>له عقد، أو عرض في عملية تعاقد (وتظلماته لا تكون إلا بعرض)</summary>
        Task<bool> InUseAsync(int id);
        Task AddAsync(SupervisionContractor contractor);
        Task UpdateAsync(SupervisionContractor contractor, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionContractor contractor);
    }
}
