using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionExecutingBranchService : SupervisionRepositoryBase, ISupervisionExecutingBranchService
    {
        public SupervisionExecutingBranchService(DataContext context) : base(context) { }

        public Task<SupervisionExecutingBranch?> GetByIdAsync(int id) =>
            _context.SupervisionExecutingBranches.FirstOrDefaultAsync(b => b.Id == id);

        private IQueryable<SupervisionExecutingBranchDto> Rows(IQueryable<SupervisionExecutingBranch> query) =>
            query.AsNoTracking().Select(b => new SupervisionExecutingBranchDto
            {
                Id = b.Id,
                BranchId = b.BranchId,
                BranchName = b.Branch.Name,
                Name = b.Name,
                IsActive = b.IsActive,
                ProjectsCount = _context.SupervisionProjects.Count(p => p.ExecutingBranchId == b.Id),
                RowVersion = b.RowVersion
            });

        public async Task<List<SupervisionExecutingBranchDto>> GetAllAsync(int? branchId, bool activeOnly)
        {
            var query = _context.SupervisionExecutingBranches.AsQueryable();
            if (branchId != null) query = query.Where(b => b.BranchId == branchId);
            if (activeOnly) query = query.Where(b => b.IsActive);
            // قائمة قصيرة: الترتيب في الذاكرة
            return (await Rows(query).ToListAsync()).OrderBy(b => b.BranchName).ThenByDescending(b => b.IsActive).ThenBy(b => b.Name).ToList();
        }

        public Task<SupervisionExecutingBranchDto?> GetDtoAsync(int id) =>
            Rows(_context.SupervisionExecutingBranches.Where(b => b.Id == id)).FirstOrDefaultAsync();

        public Task<bool> NameExistsAsync(int branchId, string name, int? excludeId = null) =>
            _context.SupervisionExecutingBranches.AnyAsync(b => b.BranchId == branchId && b.Name == name && b.Id != excludeId);

        public Task<bool> InUseAsync(int id) => _context.SupervisionProjects.AnyAsync(p => p.ExecutingBranchId == id);

        public async Task AddAsync(SupervisionExecutingBranch entity)
        {
            _context.SupervisionExecutingBranches.Add(entity);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(SupervisionExecutingBranch entity, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(entity, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionExecutingBranch entity)
        {
            _context.SupervisionExecutingBranches.Remove(entity);
            await SaveChangesAsync();
        }
    }
}
