using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public interface ISupervisionContractService
    {
        /// <summary>متتبَّع مع مشروعه ومقاوله، ومع بنوده عند الطلب</summary>
        Task<SupervisionContract?> GetByIdAsync(int id, bool withItems = false);
        Task<SupervisionContractDto?> GetDtoAsync(int id);
        Task<(List<SupervisionContractDto> Items, int Total)> SearchAsync(SupervisionContractFilterDto filter, int? branchLimit, int page, int pageSize);
        /// <summary>بنود العقد وكمية كل بند في جدول الكميات (ما أخذته منه العقود الأخرى يضعه المعالج)</summary>
        Task<List<SupervisionContractItemDto>> GetItemsAsync(int contractId);
        /// <summary>كل بند من جدول الكميات (بنسخه كلها) تعاقدت عليه عقود المشروع غير الملغاة ولا المفسوخة</summary>
        Task<List<SupervisionContractedRow>> GetContractedAsync(int projectId);
        Task<bool> NumberExistsAsync(string number, int? excludeId = null);
        /// <summary>له كفالات أو مرفقات (لا يُحذف)</summary>
        Task<bool> HasContentAsync(int contractId);
        Task AddAsync(SupervisionContract contract);
        Task UpdateAsync(SupervisionContract contract, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionContract contract);
    }
}
