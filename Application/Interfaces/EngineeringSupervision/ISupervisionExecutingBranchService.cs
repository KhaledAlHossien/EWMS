using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>قائمة الأفرع التنفيذية (أسماء بلا حسابات)</summary>
    public interface ISupervisionExecutingBranchService
    {
        Task<SupervisionExecutingBranch?> GetByIdAsync(int id);
        /// <summary>null = كل الأفرع (نظرة المؤسسة)</summary>
        Task<List<SupervisionExecutingBranchDto>> GetAllAsync(int? branchId, bool activeOnly);
        Task<SupervisionExecutingBranchDto?> GetDtoAsync(int id);
        Task<bool> NameExistsAsync(int branchId, string name, int? excludeId = null);
        Task<bool> InUseAsync(int id);
        Task AddAsync(SupervisionExecutingBranch entity);
        Task UpdateAsync(SupervisionExecutingBranch entity, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionExecutingBranch entity);
    }
}
