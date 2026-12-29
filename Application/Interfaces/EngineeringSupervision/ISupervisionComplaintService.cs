using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>تظلمات العارضين</summary>
    public interface ISupervisionComplaintService
    {
        /// <summary>متتبَّع بمقاوله وعمليته ومشروعها</summary>
        Task<SupervisionComplaint?> GetByIdAsync(int id);
        Task<SupervisionComplaintDto?> GetDtoAsync(int id);
        Task<(List<SupervisionComplaintDto> Items, int Total)> SearchAsync(SupervisionComplaintFilterDto filter, int? branchLimit, int page, int pageSize);
        Task AddAsync(SupervisionComplaint complaint);
        Task UpdateAsync(SupervisionComplaint complaint, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionComplaint complaint);
    }
}
