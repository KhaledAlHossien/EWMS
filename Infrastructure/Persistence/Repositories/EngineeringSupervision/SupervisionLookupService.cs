using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionLookupService : ISupervisionLookupService
    {
        private readonly DataContext _context;

        public SupervisionLookupService(DataContext context) => _context = context;

        public async Task<List<SupervisionEmployeeDto>> GetEmployeesAsync(int branchId) =>
            (await _context.Users.AsNoTracking()
                .Where(u => u.IsActive && u.BranchId == branchId)
                .Select(u => new SupervisionEmployeeDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    DepartmentName = u.Department == null ? null : u.Department.Name,
                    OfficeName = u.Office == null ? null : u.Office.Name
                })
                .ToListAsync())
            .OrderBy(u => u.DepartmentName).ThenBy(u => u.FullName).ThenBy(u => u.Id).ToList();

        public Task<string?> GetBranchNameAsync(int branchId) =>
            _context.Branches.Where(b => b.Id == branchId).Select(b => b.Name).FirstOrDefaultAsync();
    }
}
