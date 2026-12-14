using Application.DTOs.Request.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    public class StudyResponseService : StudyRepositoryBase, IStudyResponseService
    {
        public StudyResponseService(DataContext context) : base(context) { }

        private IQueryable<StudyAssignmentResponse> WithDetails() => _context.StudyAssignmentResponses
            .Include(r => r.Assignment).ThenInclude(a => a.Request).ThenInclude(q => q.Branch)
            .Include(r => r.Assignment).ThenInclude(a => a.FollowingDepartment)
            .Include(r => r.ProposedManager)
            .Include(r => r.CreatedBy)
            .Include(r => r.Buildings).ThenInclude(b => b.Details)
            .Include(r => r.CostItems)
            .Include(r => r.StaffEstimates).ThenInclude(s => s.Discipline)
            .Include(r => r.LogisticItems)
            .Include(r => r.StartOrder)
            .Include(r => r.DiwanTransaction).ThenInclude(t => t!.Rounds)
            .AsSplitQuery();

        public async Task<StudyAssignmentResponse?> GetByIdAsync(int id) =>
            await WithDetails().FirstOrDefaultAsync(r => r.Id == id);

        public async Task<(List<StudyAssignmentResponse> Items, int Total)> SearchAsync(
            StudyDocumentFilterDto filter, int? branchLimit, int page, int pageSize)
        {
            var query = _context.StudyAssignmentResponses.AsQueryable();
            if (branchLimit != null) query = query.Where(r => r.Assignment.Request.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(r => r.Assignment.Request.BranchId == branchId);
            if (filter.Status is int status) query = query.Where(r => (int)r.Status == status);
            if (filter.From is DateTime from) query = query.Where(r => r.ResponseDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(r => r.ResponseDate <= to.Date);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(r => r.ResponseNumber.Contains(text) || r.Assignment.AssignmentNumber.Contains(text)
                                         || (r.Assignment.ProjectCode != null && r.Assignment.ProjectCode.Contains(text))
                                         || r.Assignment.Request.MainBeneficiary.Contains(text));
            }

            var total = await query.CountAsync();
            var ordered = query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id);
            var ids = await ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(r => r.Id).ToListAsync();
            var items = await WithDetails().Where(r => ids.Contains(r.Id)).AsNoTracking().ToListAsync();
            return (items.OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
        }

        public async Task<bool> ExistsForAssignmentAsync(int assignmentId) =>
            await _context.StudyAssignmentResponses.AnyAsync(r => r.AssignmentId == assignmentId);

        public async Task<StudyAssignmentResponse> AddAsync(StudyAssignmentResponse response)
        {
            _context.StudyAssignmentResponses.Add(response);
            await SaveChangesAsync();
            return response;
        }

        public async Task UpdateAsync(StudyAssignmentResponse response, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(response, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(StudyAssignmentResponse response)
        {
            _context.StudyAssignmentResponses.Remove(response);
            await SaveChangesAsync();
        }
    }
}
