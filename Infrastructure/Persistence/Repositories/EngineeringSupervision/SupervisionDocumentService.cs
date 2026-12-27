using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionDocumentService : SupervisionRepositoryBase, ISupervisionDocumentService
    {
        public SupervisionDocumentService(DataContext context) : base(context) { }

        public Task<SupervisionDocument?> GetByIdAsync(int id) =>
            _context.SupervisionDocuments
                .Include(d => d.Project).Include(d => d.Contract!.Contractor)
                .Include(d => d.Approvals).Include(d => d.Members)
                .Include(d => d.Visit).Include(d => d.QuantityReport).Include(d => d.MaterialReport)
                .AsSplitQuery()
                .FirstOrDefaultAsync(d => d.Id == id);

        private IQueryable<SupervisionDocumentDto> Rows(IQueryable<SupervisionDocument> query, int viewerId) =>
            query.AsNoTracking().Select(d => new SupervisionDocumentDto
            {
                Id = d.Id,
                ProjectId = d.ProjectId,
                ProjectCode = d.Project.Code,
                ProjectName = d.Project.Name,
                ProjectStatus = (int)d.Project.Status,
                BranchId = d.Project.BranchId,
                Contract = d.Contract == null ? null : new SupervisionDocumentContractDto
                {
                    Id = d.Contract.Id,
                    Number = d.Contract.Number,
                    Title = d.Contract.Title,
                    ContractorName = d.Contract.Contractor.Name,
                    Status = (int)d.Contract.Status,
                    ContractDate = d.Contract.ContractDate,
                    CertifiedDate = d.Contract.CertifiedDate,
                    DurationDays = d.Contract.DurationDays,
                    CommencementDate = d.Contract.CommencementDate,
                    ActualEndDate = d.Contract.ActualEndDate
                },
                Kind = (int)d.Kind,
                Source = (int)d.Source,
                Number = d.Number,
                PaperNumber = d.PaperNumber,
                DocumentDate = d.DocumentDate,
                EffectiveDate = d.EffectiveDate,
                SiteHandoverDate = d.SiteHandoverDate,
                Summary = d.Summary,
                Status = (int)d.Status,
                StatusReason = d.StatusReason,
                AttachmentsCount = _context.SupervisionAttachments.Count(a => a.DocumentId == d.Id),
                HasSignedScan = _context.SupervisionAttachments.Any(a => a.DocumentId == d.Id && a.Kind == SupervisionAttachmentKind.SignedDocument),
                CreatedByName = d.CreatedBy.FullName,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt,
                RowVersion = d.RowVersion,
                IsMine = d.Approvals.Any(a => a.UserId == viewerId),
                ResultsEntered = d.Visit == null || d.Visit.EnteredAt != null
            });

        public Task<SupervisionDocumentDto?> GetDtoAsync(int id, int viewerId) =>
            Rows(_context.SupervisionDocuments.Where(d => d.Id == id), viewerId).FirstOrDefaultAsync();

        public Task<Dictionary<int, SupervisionDocumentDto>> GetDtosAsync(IReadOnlyCollection<int> ids, int viewerId) =>
            Rows(_context.SupervisionDocuments.Where(d => ids.Contains(d.Id)), viewerId).ToDictionaryAsync(d => d.Id);

        public async Task<(List<SupervisionDocumentDto> Items, int Total)> SearchAsync(SupervisionDocumentFilterDto filter, int? branchLimit,
            IReadOnlyCollection<SupervisionDocumentKind> kinds, int viewerId, int page, int pageSize)
        {
            var query = _context.SupervisionDocuments.Where(d => kinds.Contains(d.Kind));
            if (branchLimit != null) query = query.Where(d => d.Project.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(d => d.Project.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(d => d.ProjectId == projectId);
            if (filter.ContractId is int contractId) query = query.Where(d => d.ContractId == contractId);
            if (filter.Kind is int kind) query = query.Where(d => (int)d.Kind == kind);
            if (filter.Status is int status) query = query.Where(d => (int)d.Status == status);
            if (filter.Source is int source) query = query.Where(d => (int)d.Source == source);
            if (filter.AwaitingScan)
                query = query.Where(d => d.Status == SupervisionDocumentStatus.Draft
                    && !_context.SupervisionAttachments.Any(a => a.DocumentId == d.Id && a.Kind == SupervisionAttachmentKind.SignedDocument));
            if (filter.From is DateTime from) query = query.Where(d => d.DocumentDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(d => d.DocumentDate <= to.Date);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(d => d.Number.Contains(text) || (d.PaperNumber != null && d.PaperNumber.Contains(text))
                    || (d.Summary != null && d.Summary.Contains(text)) || d.Project.Code.Contains(text) || d.Project.Name.Contains(text));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(d => d.DocumentDate).ThenByDescending(d => d.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(d => d.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            var rows = await GetDtosAsync(ids, viewerId);
            return (ids.Where(rows.ContainsKey).Select(id => rows[id]).ToList(), total);
        }

        public async Task<Dictionary<int, List<SupervisionPersonDto>>> GetPeopleAsync(IReadOnlyCollection<int> ids) =>
            (await _context.SupervisionApprovals.AsNoTracking().Where(a => ids.Contains(a.DocumentId))
                .Select(a => new { a.DocumentId, a.Id, a.SortOrder, a.UserId, Name = a.User == null ? a.PersonName : a.User.FullName, a.Title })
                .ToListAsync())
            .GroupBy(a => a.DocumentId)
            .ToDictionary(g => g.Key, g => g.OrderBy(a => a.SortOrder).ThenBy(a => a.Id)
                .Select(a => new SupervisionPersonDto { UserId = a.UserId, Name = a.Name ?? string.Empty, Title = a.Title })
                .ToList());

        public async Task<List<SupervisionCommitteeMemberDto>> GetMembersAsync(int id) =>
            (await _context.SupervisionCommitteeMembers.AsNoTracking().Where(m => m.DocumentId == id)
                .Select(m => new { m.Id, m.SortOrder, m.UserId, Name = m.User == null ? m.PersonName : m.User.FullName, m.Role, m.JobTitle })
                .ToListAsync())
            .OrderBy(m => m.SortOrder).ThenBy(m => m.Id)
            .Select(m => new SupervisionCommitteeMemberDto { UserId = m.UserId, Name = m.Name ?? string.Empty, Role = (int)m.Role, JobTitle = m.JobTitle })
            .ToList();

        public Task<bool> HasAttachmentsAsync(int id) => _context.SupervisionAttachments.AnyAsync(a => a.DocumentId == id);

        public Task<bool> HasArchivedAsync(int contractId, SupervisionDocumentKind kind) =>
            _context.SupervisionDocuments.AnyAsync(d => d.ContractId == contractId && d.Kind == kind && d.Status == SupervisionDocumentStatus.Archived);

        public Task<int> CountOpenFindingsAsync(int contractId) =>
            _context.SupervisionFindings.CountAsync(f => f.ContractId == contractId && f.Status == SupervisionFindingStatus.Open);

        public async Task AddAsync(SupervisionDocument document)
        {
            _context.SupervisionDocuments.Add(document);
            await SaveChangesAsync();
        }

        /// <summary>الوثيقة متتبَّعة، ومعها ما غيّرته الأرشفة (العقد ومحاضر الحصر التالية): حفظ واحد يقبلها كلها أو يرفضها</summary>
        public async Task UpdateAsync(SupervisionDocument document, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(document, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionDocument document)
        {
            _context.SupervisionDocuments.Remove(document);
            await SaveChangesAsync();
        }
    }
}
