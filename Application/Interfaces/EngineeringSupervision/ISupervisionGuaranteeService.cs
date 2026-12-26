using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>التأمينات والكفالات</summary>
    public interface ISupervisionGuaranteeService
    {
        /// <summary>متتبَّعة مع عقدها ومشروعه ومقاوله</summary>
        Task<SupervisionGuarantee?> GetByIdAsync(int id);
        Task<SupervisionGuaranteeDto?> GetDtoAsync(int id);
        Task<(List<SupervisionGuaranteeDto> Items, int Total)> SearchAsync(SupervisionGuaranteeFilterDto filter, int? branchLimit, DateTime today, int page, int pageSize);
        Task<bool> HasFilesAsync(int id);
        Task AddAsync(SupervisionGuarantee guarantee);
        Task UpdateAsync(SupervisionGuarantee guarantee, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionGuarantee guarantee);

        /// <summary>المحجوزة التي لها تاريخ انتهاء ولم يُرسل تنبيهها الثاني، في مشاريع غير ملغاة</summary>
        Task<List<SupervisionGuaranteeAlertRow>> GetAlertRowsAsync();
        /// <summary>null = بلا تغيير</summary>
        Task MarkAlertsAsync(int id, DateTime? first, DateTime? second);
    }
}
