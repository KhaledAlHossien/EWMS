using Application.DTOs.Request.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    public class StudyAssignmentService : StudyRepositoryBase, IStudyAssignmentService
    {
        public StudyAssignmentService(DataContext context) : base(context) { }

        private IQueryable<StudyAssignment> WithDetails() => _context.StudyAssignments
            .Include(a => a.Request).ThenInclude(r => r.Branch)
            .Include(a => a.Request).ThenInclude(r => r.StudyBranch)
            .Include(a => a.FollowingDepartment)
            .Include(a => a.CreatedBy)
            .Include(a => a.Response);

        public async Task<StudyAssignment?> GetByIdAsync(int id) =>
            await WithDetails().FirstOrDefaultAsync(a => a.Id == id);

        public async Task<(List<StudyAssignment> Items, int Total)> SearchAsync(
            StudyDocumentFilterDto filter, int? branchLimit, int page, int pageSize)
        {
            var query = _context.StudyAssignments.AsQueryable();
            if (branchLimit != null) query = query.Where(a => a.Request.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(a => a.Request.BranchId == branchId);
            if (filter.Status is int status) query = query.Where(a => (int)a.Status == status);
            if (filter.From is DateTime from) query = query.Where(a => a.AssignmentDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(a => a.AssignmentDate <= to.Date);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(a => a.AssignmentNumber.Contains(text) || (a.ProjectCode != null && a.ProjectCode.Contains(text))
                                         || a.Request.RequestNumber.Contains(text) || a.Request.MainBeneficiary.Contains(text));
            }

            var total = await query.CountAsync();
            var items = await WithDetails().Where(a => query.Select(q => q.Id).Contains(a.Id))
                .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .AsNoTracking().ToListAsync();
            return (items, total);
        }

        public async Task<bool> ExistsForRequestAsync(int requestId) =>
            await _context.StudyAssignments.AnyAsync(a => a.RequestId == requestId);

        public async Task<bool> ProjectCodeExistsAsync(string code, int? excludeAssignmentId = null) =>
            await _context.StudyAssignments.AnyAsync(a => a.ProjectCode == code && a.Id != excludeAssignmentId)
            // مشروع التكليف نفسه لا يُعدّ تكراراً (كوده منسوخ منه)؛ مشاريع الأفرع الجغرافية بلا تكليف فتُعدّ دائماً
            || await _context.StudyProjects.AnyAsync(p => p.Code == code
                && (excludeAssignmentId == null || p.Request.Assignment == null || p.Request.Assignment.Id != excludeAssignmentId));

        public async Task<StudyAssignment> AddAsync(StudyAssignment assignment)
        {
            _context.StudyAssignments.Add(assignment);
            await SaveChangesAsync();
            return assignment;
        }

        public async Task UpdateAsync(StudyAssignment assignment, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(assignment, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(StudyAssignment assignment)
        {
            _context.StudyAssignments.Remove(assignment);
            await SaveChangesAsync();
        }
    }
}
