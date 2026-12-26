using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public interface ISupervisionLookupService
    {
        /// <summary>موظفو الفرع النشطون بالاسم والقسم والمكتب فقط</summary>
        Task<List<SupervisionEmployeeDto>> GetEmployeesAsync(int branchId);
        Task<string?> GetBranchNameAsync(int branchId);
    }
}
