using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionComplaintService : SupervisionRepositoryBase, ISupervisionComplaintService
    {
        public SupervisionComplaintService(DataContext context) : base(context) { }

        public Task<SupervisionComplaint?> GetByIdAsync(int id) =>
            _context.SupervisionComplaints.Include(c => c.Tender.Project).Include(c => c.Contractor).FirstOrDefaultAsync(c => c.Id == id);

        private Task<List<SupervisionComplaintDto>> RowsAsync(IReadOnlyCollection<int> ids) =>
            _context.SupervisionComplaints.AsNoTracking().Where(c => ids.Contains(c.Id)).Select(c => new SupervisionComplaintDto
            {
                Id = c.Id,
                TenderId = c.TenderId,
                TenderNumber = c.Tender.Number,
                TenderTitle = c.Tender.Title,
                ProjectId = c.Tender.ProjectId,
                ProjectCode = c.Tender.Project.Code,
                ProjectStatus = (int)c.Tender.Project.Status,
                BranchId = c.Tender.Project.BranchId,
                ContractorId = c.ContractorId,
                ContractorName = c.Contractor.Name,
                FiledAt = c.FiledAt,
                Text = c.Text,
                Decision = (int)c.Decision,
                DecisionNote = c.DecisionNote,
                DecidedAt = c.DecidedAt,
                DecidedByName = c.DecidedBy == null ? null : c.DecidedBy.FullName,
                CreatedByName = c.CreatedBy.FullName,
                CreatedAt = c.CreatedAt,
                RowVersion = c.RowVersion
            }).ToListAsync();

        public async Task<SupervisionComplaintDto?> GetDtoAsync(int id) => (await RowsAsync([id])).SingleOrDefault();

        public async Task<(List<SupervisionComplaintDto> Items, int Total)> SearchAsync(SupervisionComplaintFilterDto filter, int? branchLimit, int page, int pageSize)
        {
            var query = _context.SupervisionComplaints.AsQueryable();
            if (branchLimit != null) query = query.Where(c => c.Tender.Project.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(c => c.Tender.Project.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(c => c.Tender.ProjectId == projectId);
            if (filter.TenderId is int tenderId) query = query.Where(c => c.TenderId == tenderId);
            if (filter.ContractorId is int contractorId) query = query.Where(c => c.ContractorId == contractorId);
            if (filter.Decision is int decision) query = query.Where(c => (int)c.Decision == decision);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(c => c.Text.Contains(text) || c.Contractor.Name.Contains(text) || c.Tender.Number.Contains(text) || c.Tender.Title.Contains(text));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(c => c.FiledAt).ThenByDescending(c => c.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(c => c.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            return ((await RowsAsync(ids)).OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
        }

        public async Task AddAsync(SupervisionComplaint complaint)
        {
            _context.SupervisionComplaints.Add(complaint);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(SupervisionComplaint complaint, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(complaint, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionComplaint complaint)
        {
            _context.SupervisionComplaints.Remove(complaint);
            await SaveChangesAsync();
        }
    }
}
