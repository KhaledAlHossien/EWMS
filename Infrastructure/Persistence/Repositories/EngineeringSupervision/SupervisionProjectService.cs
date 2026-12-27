using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionProjectService : SupervisionRepositoryBase, ISupervisionProjectService
    {
        public SupervisionProjectService(DataContext context) : base(context) { }

        public Task<SupervisionProject?> GetByIdAsync(int id) =>
            _context.SupervisionProjects.FirstOrDefaultAsync(p => p.Id == id);

        public Task<SupervisionProject?> GetByStudyAsync(int studyProjectId) =>
            _context.SupervisionProjects.FirstOrDefaultAsync(p => p.StudyProjectId == studyProjectId);

        // إسقاط مباشر بلا تحميل كيانات المستخدمين (أسماؤهم nvarchar(max))؛ الأعداد تخدمها فهارس العقود والسجل
        private IQueryable<SupervisionProjectDto> Rows(IQueryable<SupervisionProject> query) =>
            query.AsNoTracking().Select(p => new SupervisionProjectDto
            {
                Id = p.Id,
                BranchId = p.BranchId,
                BranchName = p.Branch.Name,
                Code = p.Code,
                Name = p.Name,
                StudyProjectId = p.StudyProjectId,
                StudyVersion = p.StudyVersion,
                StudyCurrentVersion = p.StudyProject == null ? null : p.StudyProject.Version,
                ExecutingBranchId = p.ExecutingBranchId,
                ExecutingBranchName = p.ExecutingBranch.Name,
                SiteId = p.SiteId,
                SiteName = p.Site == null ? null : p.Site.Name,
                FollowerUserId = p.FollowerUserId,
                FollowerName = p.Follower == null ? null : p.Follower.FullName,
                OwnerBeneficiaryId = p.OwnerBeneficiaryId,
                OwnerName = p.OwnerName,
                SubBeneficiaryId = p.SubBeneficiaryId,
                SubOwnerName = p.SubOwnerName,
                GovernorateCode = p.GovernorateCode,
                Area = p.Area,
                WorkType = (int)p.WorkType,
                ExecutionOrderNumber = p.ExecutionOrderNumber,
                ExecutionOrderDate = p.ExecutionOrderDate,
                OwnerContractNumber = p.OwnerContractNumber,
                OwnerContractDate = p.OwnerContractDate,
                Status = (int)p.Status,
                LastActivityAt = _context.SupervisionActivityLogs.Where(l => l.ProjectId == p.Id).Max(l => (DateTime?)l.CreatedAt) ?? p.CreatedAt,
                ContractsCount = p.Contracts.Count,
                OpenContractsCount = p.Contracts.Count(c => c.Status != SupervisionContractStatus.FinallyAccepted
                    && c.Status != SupervisionContractStatus.Terminated && c.Status != SupervisionContractStatus.Cancelled),
                HeldGuaranteesCount = _context.SupervisionGuarantees.Count(g => g.Contract!.ProjectId == p.Id && g.Status == SupervisionGuaranteeStatus.Held),
                CurrentBoqId = p.Boqs.Where(b => b.IsCurrent).Select(b => (int?)b.Id).FirstOrDefault(),
                CurrentBoqVersion = p.Boqs.Where(b => b.IsCurrent).Select(b => (int?)b.VersionNumber).FirstOrDefault(),
                AttachmentsCount = _context.SupervisionAttachments.Count(a => a.ProjectId == p.Id),
                DocumentsCount = _context.SupervisionDocuments.Count(d => d.ProjectId == p.Id),
                DraftDocumentsCount = _context.SupervisionDocuments.Count(d => d.ProjectId == p.Id && d.Status == SupervisionDocumentStatus.Draft),
                Notes = p.Notes,
                CreatedByName = p.CreatedBy.FullName,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                RowVersion = p.RowVersion
            });

        public Task<SupervisionProjectDto?> GetDtoAsync(int id) =>
            Rows(_context.SupervisionProjects.Where(p => p.Id == id)).FirstOrDefaultAsync();

        public async Task<(List<SupervisionProjectDto> Items, int Total)> SearchAsync(SupervisionProjectFilterDto filter, int? branchLimit, int viewerId, int page, int pageSize)
        {
            var query = _context.SupervisionProjects.AsQueryable();
            if (branchLimit != null) query = query.Where(p => p.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(p => p.BranchId == branchId);
            if (filter.Status is int status) query = query.Where(p => (int)p.Status == status);
            if (filter.ExecutingBranchId is int executing) query = query.Where(p => p.ExecutingBranchId == executing);
            if (filter.SiteId is int siteId) query = query.Where(p => p.SiteId == siteId);
            if (filter.FollowerUserId is int follower) query = query.Where(p => p.FollowerUserId == follower);
            if (filter.Mine) query = query.Where(p => p.FollowerUserId == viewerId);
            if (filter.WorkType is int workType) query = query.Where(p => (int)p.WorkType == workType);
            if (filter.From is DateTime from) query = query.Where(p => p.ExecutionOrderDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(p => p.ExecutionOrderDate <= to.Date);
            if (!string.IsNullOrWhiteSpace(filter.GovernorateCode))
            {
                var governorate = filter.GovernorateCode.Trim();
                query = query.Where(p => p.GovernorateCode == governorate);
            }
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(p => p.Code.Contains(text) || p.Name.Contains(text) || p.OwnerName.Contains(text) || p.ExecutionOrderNumber.Contains(text));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(p => p.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            var rows = await Rows(_context.SupervisionProjects.Where(p => ids.Contains(p.Id))).ToListAsync();
            return (rows.OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
        }

        public Task<bool> CodeExistsAsync(int branchId, string code, int? excludeId = null) =>
            _context.SupervisionProjects.AnyAsync(p => p.BranchId == branchId && p.Code == code && p.Id != excludeId);

        public async Task<bool> HasContentAsync(int projectId) =>
            await _context.SupervisionBoqs.AnyAsync(b => b.ProjectId == projectId)
            || await _context.SupervisionContracts.AnyAsync(c => c.ProjectId == projectId)
            || await _context.SupervisionDocuments.AnyAsync(d => d.ProjectId == projectId)
            || await _context.SupervisionAttachments.AnyAsync(a => a.ProjectId == projectId);

        public async Task AddAsync(SupervisionProject project)
        {
            _context.SupervisionProjects.Add(project);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(SupervisionProject project, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(project, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionProject project)
        {
            _context.SupervisionProjects.Remove(project);
            await SaveChangesAsync();
        }

        public async Task<List<SupervisionStaleRow>> GetStaleRowsAsync() =>
            (await _context.SupervisionProjects.AsNoTracking().Where(p => p.Status == SupervisionProjectStatus.Running)
                .Select(p => new
                {
                    p.Id,
                    p.BranchId,
                    p.Code,
                    p.Name,
                    p.FollowerUserId,
                    LastActivityAt = _context.SupervisionActivityLogs.Where(l => l.ProjectId == p.Id).Max(l => (DateTime?)l.CreatedAt) ?? p.CreatedAt,
                    p.StaleNotifiedAt
                })
                .ToListAsync())
            .Select(r => new SupervisionStaleRow(r.Id, r.BranchId, r.Code, r.Name, r.FollowerUserId, r.LastActivityAt, r.StaleNotifiedAt))
            .ToList();

        public Task MarkStaleNotifiedAsync(int projectId, DateTime at) =>
            MarkAsync(_context.SupervisionProjects.Where(p => p.Id == projectId), p => p.StaleNotifiedAt = at);
    }
}
