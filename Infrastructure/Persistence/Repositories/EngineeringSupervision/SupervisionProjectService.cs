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

        /// <summary>الأسطر وحدها، ثم كل عدد باستعلام صغير (للسبب المكتوب في SupervisionDocumentService.GetDtosAsync)</summary>
        private async Task<List<SupervisionProjectDto>> RowsAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionProjects.AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new SupervisionProjectDto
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
                LastActivityAt = p.CreatedAt,
                Notes = p.Notes,
                CreatedByName = p.CreatedBy.FullName,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                RowVersion = p.RowVersion
            }).ToListAsync();
            if (rows.Count == 0) return rows;

            var activity = await _context.SupervisionActivityLogs.Where(l => l.ProjectId != null && ids.Contains(l.ProjectId.Value)).GroupBy(l => l.ProjectId!.Value)
                .Select(g => new { g.Key, Last = g.Max(l => l.CreatedAt) }).ToDictionaryAsync(g => g.Key, g => g.Last);
            var contracts = await _context.SupervisionContracts.Where(c => ids.Contains(c.ProjectId)).GroupBy(c => c.ProjectId)
                .Select(g => new
                {
                    g.Key,
                    Count = g.Count(),
                    Open = g.Count(c => c.Status != SupervisionContractStatus.FinallyAccepted
                        && c.Status != SupervisionContractStatus.Terminated && c.Status != SupervisionContractStatus.Cancelled),
                    Executed = g.Count(c => c.Status == SupervisionContractStatus.FinallyAccepted || c.Status == SupervisionContractStatus.Terminated)
                }).ToDictionaryAsync(g => g.Key);
            var tenders = await _context.SupervisionTenders.Where(t => ids.Contains(t.ProjectId)).GroupBy(t => t.ProjectId)
                .Select(g => new
                {
                    g.Key,
                    Count = g.Count(),
                    Open = g.Count(t => t.Status != SupervisionTenderStatus.Contracted && t.Status != SupervisionTenderStatus.Failed && t.Status != SupervisionTenderStatus.Cancelled)
                }).ToDictionaryAsync(g => g.Key);
            var guarantees = await _context.SupervisionGuarantees.Where(g => g.Status == SupervisionGuaranteeStatus.Held && g.ContractId != null && ids.Contains(g.Contract!.ProjectId))
                .GroupBy(g => g.Contract!.ProjectId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var bidGuarantees = tenders.Count == 0 ? [] : await _context.SupervisionGuarantees
                .Where(g => g.Status == SupervisionGuaranteeStatus.Held && g.BidId != null && ids.Contains(g.Bid!.Tender.ProjectId))
                .GroupBy(g => g.Bid!.Tender.ProjectId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var boqs = (await _context.SupervisionBoqs.AsNoTracking().Where(b => b.IsCurrent && ids.Contains(b.ProjectId))
                .Select(b => new { b.ProjectId, b.Id, b.VersionNumber }).ToListAsync()).ToLookup(b => b.ProjectId);
            var documents = await _context.SupervisionDocuments.Where(d => d.ProjectId != null && ids.Contains(d.ProjectId.Value)).GroupBy(d => d.ProjectId!.Value)
                .Select(g => new
                {
                    g.Key,
                    Count = g.Count(),
                    Drafts = g.Count(d => d.Status != SupervisionDocumentStatus.Archived && d.Status != SupervisionDocumentStatus.Cancelled)
                }).ToDictionaryAsync(g => g.Key);
            var files = await _context.SupervisionAttachments.Where(a => a.ProjectId != null && ids.Contains(a.ProjectId.Value)).GroupBy(a => a.ProjectId!.Value)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);

            foreach (var row in rows)
            {
                if (activity.TryGetValue(row.Id, out var last)) row.LastActivityAt = last;
                if (contracts.TryGetValue(row.Id, out var signed)) (row.ContractsCount, row.OpenContractsCount, row.ExecutedContractsCount) = (signed.Count, signed.Open, signed.Executed);
                if (documents.TryGetValue(row.Id, out var papers)) (row.DocumentsCount, row.DraftDocumentsCount) = (papers.Count, papers.Drafts);
                if (boqs[row.Id].FirstOrDefault() is { } boq) (row.CurrentBoqId, row.CurrentBoqVersion) = (boq.Id, boq.VersionNumber);
                if (tenders.TryGetValue(row.Id, out var offered)) (row.TendersCount, row.OpenTendersCount) = (offered.Count, offered.Open);
                row.HeldGuaranteesCount = guarantees.GetValueOrDefault(row.Id) + bidGuarantees.GetValueOrDefault(row.Id);
                row.AttachmentsCount = files.GetValueOrDefault(row.Id);
            }
            return rows;
        }

        public async Task<SupervisionProjectDto?> GetDtoAsync(int id) => (await RowsAsync([id])).SingleOrDefault();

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
            return ((await RowsAsync(ids)).OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
        }

        public Task<List<SupervisionProjectOptionDto>> GetOptionsAsync(string? search, int? branchLimit, int? branchId, int limit)
        {
            var query = _context.SupervisionProjects.AsNoTracking().Where(p => (branchLimit == null || p.BranchId == branchLimit) && (branchId == null || p.BranchId == branchId));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var text = search.Trim();
                query = query.Where(p => p.Code.Contains(text) || p.Name.Contains(text));
            }
            return query.OrderBy(p => p.Code).ThenBy(p => p.Id).Take(limit)
                .Select(p => new SupervisionProjectOptionDto { Id = p.Id, Code = p.Code, Name = p.Name, BranchId = p.BranchId, Status = (int)p.Status }).ToListAsync();
        }

        public Task<bool> CodeExistsAsync(int branchId, string code, int? excludeId = null) =>
            _context.SupervisionProjects.AnyAsync(p => p.BranchId == branchId && p.Code == code && p.Id != excludeId);

        public async Task<bool> HasContentAsync(int projectId) =>
            await _context.SupervisionBoqs.AnyAsync(b => b.ProjectId == projectId)
            || await _context.SupervisionTenders.AnyAsync(t => t.ProjectId == projectId)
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
