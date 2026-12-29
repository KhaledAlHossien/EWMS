using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.QualityReports;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionVisitService : SupervisionRepositoryBase, ISupervisionVisitService
    {
        public SupervisionVisitService(DataContext context) : base(context) { }

        public Task LoadChecksAsync(SupervisionVisit visit) => _context.Entry(visit).Collection(v => v.Checks).LoadAsync();

        public async Task<(List<int> Ids, int Total)> SearchAsync(SupervisionVisitFilterDto filter, int? branchLimit, int? staffId, DateTime now, int page, int pageSize)
        {
            var query = _context.SupervisionDocuments.Where(d => d.Kind == SupervisionDocumentKind.FieldVisit);
            if (branchLimit != null) query = query.Where(d => d.BranchId == branchLimit);
            if (staffId is int staff) query = query.Where(d => d.Approvals.Any(a => a.UserId == staff));
            if (filter.BranchId is int branchId) query = query.Where(d => d.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(d => d.ProjectId == projectId);
            if (filter.ContractId is int contractId) query = query.Where(d => d.ContractId == contractId);
            if (filter.VisitType is int type) query = query.Where(d => (int)d.Visit!.VisitType == type);
            if (filter.UserId is int userId) query = query.Where(d => d.Approvals.Any(a => a.UserId == userId));
            if (filter.From is DateTime from) query = query.Where(d => d.DocumentDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(d => d.DocumentDate <= to.Date);
            if (filter.State is int state) query = InState(query, (SupervisionVisitState)state, now);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(d => d.Number.Contains(text) || (d.PaperNumber != null && d.PaperNumber.Contains(text))
                    || d.Project!.Code.Contains(text) || d.Project.Name.Contains(text)
                    || d.Approvals.Any(a => (a.PersonName != null && a.PersonName.Contains(text)) || (a.User != null && a.User.FullName.Contains(text))));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(d => d.Visit!.VisitedAt ?? d.Visit.PlannedAt).ThenByDescending(d => d.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(d => d.Id).ToListAsync();
            return (ids, total);
        }

        /// <summary>الحالات كما تحسبها SupervisionVisitRules.StateOf (وللتقرير أيضاً)</summary>
        public static IQueryable<SupervisionDocument> InState(IQueryable<SupervisionDocument> query, SupervisionVisitState state, DateTime now) => state switch
        {
            SupervisionVisitState.Planned => query.Where(d => d.Status == SupervisionDocumentStatus.Draft && d.Visit!.EnteredAt == null && d.Visit.PlannedAt > now),
            SupervisionVisitState.AwaitingResults => query.Where(d => d.Status == SupervisionDocumentStatus.Draft && d.Visit!.EnteredAt == null && d.Visit.PlannedAt <= now),
            SupervisionVisitState.AwaitingArchive => query.Where(d => d.Status == SupervisionDocumentStatus.Draft && d.Visit!.EnteredAt != null),
            SupervisionVisitState.Archived => query.Where(d => d.Status == SupervisionDocumentStatus.Archived),
            SupervisionVisitState.Cancelled => query.Where(d => d.Status == SupervisionDocumentStatus.Cancelled),
            _ => query.Where(d => false)
        };

        public async Task<Dictionary<int, SupervisionVisitDto>> GetDtosAsync(IReadOnlyCollection<int> ids) =>
            (await _context.SupervisionVisits.AsNoTracking().Where(v => ids.Contains(v.DocumentId))
                .Select(v => new
                {
                    v.DocumentId,
                    Dto = new SupervisionVisitDto
                    {
                        VisitType = (int)v.VisitType,
                        PlannedAt = v.PlannedAt,
                        VisitedAt = v.VisitedAt,
                        EnteredAt = v.EnteredAt,
                        EnteredByName = v.EnteredBy == null ? null : v.EnteredBy.FullName,
                        ContractorRepresentative = v.ContractorRepresentative,
                        SiteEngineer = v.SiteEngineer,
                        WorksInProgress = v.WorksInProgress,
                        WorkProgressPercent = v.WorkProgressPercent,
                        Recommendations = v.Recommendations,
                        ReferredTo = v.ReferredTo,
                        NextVisitDate = v.NextVisitDate,
                        NonConformingCount = v.Checks.Count(c => c.Result == SupervisionCheckResult.NonConforming),
                        FindingsCount = _context.SupervisionFindings.Count(f => f.OpenedInDocumentId == v.DocumentId),
                        ClosedFindingsCount = _context.SupervisionFindingFollowUps.Count(u => u.DocumentId == v.DocumentId && u.Result == SupervisionFollowUpResult.Closed)
                    }
                })
                .ToListAsync())
            .ToDictionary(v => v.DocumentId, v => v.Dto);

        public async Task<Dictionary<int, SupervisionQualityReportDto>> GetQualityDtosAsync(IReadOnlyCollection<int> ids) =>
            (await _context.SupervisionVisits.AsNoTracking().Where(v => ids.Contains(v.DocumentId))
                .Select(v => new
                {
                    v.DocumentId,
                    References = v.CheckedReferences,
                    Dto = new SupervisionQualityReportDto
                    {
                        VisitedAt = v.VisitedAt ?? v.PlannedAt,
                        Recommendations = v.Recommendations,
                        ConformingCount = v.Checks.Count(c => c.Result == SupervisionCheckResult.Conforming),
                        ConformingWithNotesCount = v.Checks.Count(c => c.Result == SupervisionCheckResult.ConformingWithNotes),
                        NonConformingCount = v.Checks.Count(c => c.Result == SupervisionCheckResult.NonConforming),
                        SevereCount = v.Checks.Count(c => c.Result == SupervisionCheckResult.SevereNonConformity),
                        FindingsCount = _context.SupervisionFindings.Count(f => f.OpenedInDocumentId == v.DocumentId),
                        ClosedFindingsCount = _context.SupervisionFindingFollowUps.Count(u => u.DocumentId == v.DocumentId && u.Result == SupervisionFollowUpResult.Closed)
                    }
                })
                .ToListAsync())
            .ToDictionary(v => v.DocumentId, v =>
            {
                v.Dto.CheckedReferences = SupervisionQualityReportRules.List(v.References);
                return v.Dto;
            });

        public async Task<List<SupervisionVisitCheckDto>> GetChecksAsync(int documentId) =>
            await _context.SupervisionVisitChecks.AsNoTracking().Where(c => c.VisitId == documentId)
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
                .Select(c => new SupervisionVisitCheckDto
                {
                    Id = c.Id,
                    ContractItemId = c.ContractItemId,
                    ContractItemCode = c.ContractItem == null ? null : c.ContractItem.Code,
                    Subject = c.Subject,
                    Reference = c.Reference,
                    Result = (int)c.Result,
                    FindingId = c.FindingId,
                    FindingRefNumber = c.Finding == null ? null : c.Finding.RefNumber
                })
                .ToListAsync();

        public Task<DateTime?> GetPreviousAsync(int contractId, int exceptId, DateTime before) =>
            _context.SupervisionVisits.Where(v => v.Document.ContractId == contractId && v.Document.Kind == SupervisionDocumentKind.FieldVisit
                    && v.DocumentId != exceptId && v.VisitedAt != null && v.VisitedAt < before)
                .MaxAsync(v => v.VisitedAt);

        public async Task AddAsync(SupervisionDocument document, IReadOnlyCollection<SupervisionFinding> added)
        {
            _context.SupervisionDocuments.Add(document);
            _context.SupervisionFindings.AddRange(added);
            await SaveChangesAsync();
        }

        public async Task SaveAsync(SupervisionDocument document, IReadOnlyCollection<SupervisionFinding> added, IReadOnlyCollection<SupervisionFinding> removed, byte[]? expectedRowVersion)
        {
            ExpectVersion(document, expectedRowVersion);
            _context.SupervisionFindings.AddRange(added);
            await RemoveAsync(removed);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionDocument document, IReadOnlyCollection<SupervisionFinding> opened)
        {
            await RemoveAsync(opened);
            _context.SupervisionDocuments.Remove(document);
            await SaveChangesAsync();
        }

        /// <summary>صور الملاحظة المحذوفة تبقى مرفقات للزيارة بلا ربط (تُحمَّل كي يفكّها EF، والقاعدة تفعلها بـ SET NULL)</summary>
        private async Task RemoveAsync(IReadOnlyCollection<SupervisionFinding> findings)
        {
            if (findings.Count == 0) return;
            var ids = findings.Select(f => f.Id).ToList();
            await _context.SupervisionAttachments.Where(a => a.FindingId != null && ids.Contains(a.FindingId.Value)).LoadAsync();
            _context.SupervisionFindings.RemoveRange(findings);
        }

        // ════════════════════ التنبيه الدوري ════════════════════

        public async Task<List<SupervisionVisitDueRow>> GetResultsDueRowsAsync() =>
            (await _context.SupervisionVisits.AsNoTracking()
                .Where(v => v.EnteredAt == null && v.EntryReminderAt == null && v.Document.Status == SupervisionDocumentStatus.Draft
                    && (v.Document.Project!.Status == SupervisionProjectStatus.Running || v.Document.Project.Status == SupervisionProjectStatus.Suspended))
                .Select(v => new
                {
                    v.DocumentId,
                    v.Document.Number,
                    v.PlannedAt,
                    v.Document.CreatedAt,
                    v.Document.BranchId,
                    v.Document.Project!.FollowerUserId,
                    v.Document.Project.Code,
                    v.Document.Project.Name,
                    StaffIds = v.Document.Approvals.Where(a => a.UserId != null).Select(a => a.UserId!.Value).ToList()
                })
                .ToListAsync())
            .Select(v => new SupervisionVisitDueRow(v.DocumentId, v.Number, v.PlannedAt, v.CreatedAt, v.BranchId, v.FollowerUserId, v.Code, v.Name, v.StaffIds))
            .ToList();

        public async Task<List<SupervisionNextVisitRow>> GetNextVisitRowsAsync(DateTime until)
        {
            var day = until.Date;
            return (await _context.SupervisionVisits.AsNoTracking()
                .Where(v => v.NextVisitDate != null && v.NextVisitDate <= day && v.NextVisitReminderAt == null && v.EnteredAt != null
                    && v.Document.Status != SupervisionDocumentStatus.Cancelled && v.Document.Project!.Status == SupervisionProjectStatus.Running
                    && v.Document.Contract!.Status != SupervisionContractStatus.FinallyAccepted && v.Document.Contract.Status != SupervisionContractStatus.Terminated
                    && v.Document.Contract.Status != SupervisionContractStatus.Cancelled
                    // زيارة بعدها — تمت أو مخططة — تغني عن التذكير
                    && !_context.SupervisionVisits.Any(o => o.DocumentId != v.DocumentId && o.Document.ContractId == v.Document.ContractId
                        && o.Document.Kind == SupervisionDocumentKind.FieldVisit
                        && o.Document.Status != SupervisionDocumentStatus.Cancelled && (o.VisitedAt ?? o.PlannedAt) > v.VisitedAt))
                .Select(v => new
                {
                    v.DocumentId,
                    v.Document.Number,
                    v.NextVisitDate,
                    ContractId = v.Document.Contract!.Id,
                    ContractNumber = v.Document.Contract.Number,
                    v.Document.Contract.Title,
                    v.Document.BranchId,
                    v.Document.Project!.FollowerUserId,
                    v.Document.Project.Code,
                    v.Document.Project.Name
                })
                .ToListAsync())
            .Select(v => new SupervisionNextVisitRow(v.DocumentId, v.Number, v.NextVisitDate!.Value, v.ContractId, v.ContractNumber, v.Title, v.BranchId, v.FollowerUserId, v.Code, v.Name))
            .ToList();
        }

        public Task MarkResultsRemindedAsync(int documentId, DateTime at) =>
            MarkAsync(_context.SupervisionVisits.Where(v => v.DocumentId == documentId), v => v.EntryReminderAt = at);

        public Task MarkNextVisitRemindedAsync(int documentId, DateTime at) =>
            MarkAsync(_context.SupervisionVisits.Where(v => v.DocumentId == documentId), v => v.NextVisitReminderAt = at);
    }
}
