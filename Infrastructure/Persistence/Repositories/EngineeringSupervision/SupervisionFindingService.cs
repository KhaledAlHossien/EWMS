using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionFindingService : SupervisionRepositoryBase, ISupervisionFindingService
    {
        public SupervisionFindingService(DataContext context) : base(context) { }

        public Task<List<SupervisionFinding>> GetForContractAsync(int contractId) =>
            _context.SupervisionFindings.Where(f => f.ContractId == contractId)
                .Include(f => f.OpenedIn.Visit)
                .Include(f => f.FollowUps).ThenInclude(u => u.Document.Visit)
                .AsSplitQuery()
                .ToListAsync();

        public Task<List<int>> GetCheckedElsewhereAsync(IReadOnlyCollection<int> findingIds, int exceptDocumentId) =>
            _context.SupervisionVisitChecks.Where(c => c.FindingId != null && findingIds.Contains(c.FindingId.Value) && c.VisitId != exceptDocumentId)
                .Select(c => c.Finding!.RefNumber).Distinct().ToListAsync();

        /// <summary>الأسطر وحدها، ثم عدد متابعاتها وصورها باستعلامين صغيرين (للسبب المكتوب في SupervisionDocumentService.GetDtosAsync)</summary>
        private async Task<List<SupervisionFindingDto>> RowsAsync(IQueryable<SupervisionFinding> query)
        {
            var rows = await query.AsNoTracking().Select(f => new SupervisionFindingDto
            {
                Id = f.Id,
                RefNumber = f.RefNumber,
                ProjectId = f.Contract.ProjectId,
                ProjectCode = f.Contract.Project.Code,
                ProjectName = f.Contract.Project.Name,
                ContractId = f.ContractId,
                ContractNumber = f.Contract.Number,
                ContractTitle = f.Contract.Title,
                ContractorName = f.Contract.Contractor.Name,
                OpenedInDocumentId = f.OpenedInDocumentId,
                OpenedInNumber = f.OpenedIn.Number,
                OpenedAt = f.OpenedIn.Visit!.VisitedAt ?? f.OpenedIn.DocumentDate,
                ContractItemId = f.ContractItemId,
                ContractItemCode = f.ContractItem == null ? null : f.ContractItem.Code,
                Description = f.Description,
                Location = f.Location,
                Priority = (int)f.Priority,
                CorrectiveAction = f.CorrectiveAction,
                ResponsibleParty = f.ResponsibleParty,
                FirstDueDate = f.FirstDueDate,
                DueDate = f.DueDate,
                Status = (int)f.Status,
                ClosedInDocumentId = f.ClosedInDocumentId,
                ClosedInNumber = f.ClosedIn == null ? null : f.ClosedIn.Number,
                ClosedAt = f.ClosedIn == null ? null : f.ClosedIn.Visit!.VisitedAt ?? f.ClosedIn.DocumentDate
            }).ToListAsync();
            if (rows.Count == 0) return rows;

            var ids = rows.Select(r => r.Id).ToList();
            var followUps = await _context.SupervisionFindingFollowUps.Where(u => ids.Contains(u.FindingId)).GroupBy(u => u.FindingId)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var photos = await _context.SupervisionAttachments.Where(a => a.FindingId != null && ids.Contains(a.FindingId.Value)).GroupBy(a => a.FindingId!.Value)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            foreach (var row in rows)
                (row.FollowUpsCount, row.PhotosCount) = (followUps.GetValueOrDefault(row.Id), photos.GetValueOrDefault(row.Id));
            return rows;
        }

        public async Task<(List<SupervisionFindingDto> Items, int Total)> SearchAsync(SupervisionFindingFilterDto filter, int? branchLimit, DateTime today, int page, int pageSize)
        {
            var query = _context.SupervisionFindings.AsQueryable();
            if (branchLimit != null) query = query.Where(f => f.Contract.Project.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(f => f.Contract.Project.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(f => f.Contract.ProjectId == projectId);
            if (filter.ContractId is int contractId) query = query.Where(f => f.ContractId == contractId);
            if (filter.Status is int status) query = query.Where(f => (int)f.Status == status);
            if (filter.Priority is int priority) query = query.Where(f => (int)f.Priority == priority);
            if (filter.Overdue) query = query.Where(f => f.Status == SupervisionFindingStatus.Open && f.DueDate < today.Date);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(f => f.Description.Contains(text) || (f.Location != null && f.Location.Contains(text))
                    || (f.ResponsibleParty != null && f.ResponsibleParty.Contains(text))
                    || f.Contract.Project.Code.Contains(text) || f.Contract.Project.Name.Contains(text));
            }

            var total = await query.CountAsync();
            // المفتوحة أولاً: المؤرخة بترتيب موعدها ثم ما لا موعد له
            var ids = await query.OrderBy(f => f.Status).ThenBy(f => f.DueDate == null).ThenBy(f => f.DueDate).ThenByDescending(f => f.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(f => f.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            return ((await RowsAsync(_context.SupervisionFindings.Where(f => ids.Contains(f.Id)))).OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
        }

        public async Task<SupervisionFindingDto?> GetDtoAsync(int id) =>
            (await RowsAsync(_context.SupervisionFindings.Where(f => f.Id == id))).SingleOrDefault();

        public Task<SupervisionFindingOwner?> GetOwnerAsync(int id) =>
            _context.SupervisionFindings.Where(f => f.Id == id)
                .Select(f => new SupervisionFindingOwner(f.ContractId, f.Contract.Project.BranchId)).FirstOrDefaultAsync();

        public async Task<List<SupervisionFindingDto>> GetOpenedInAsync(int documentId) =>
            (await RowsAsync(_context.SupervisionFindings.Where(f => f.OpenedInDocumentId == documentId))).OrderBy(f => f.RefNumber).ToList();

        public async Task<List<SupervisionFindingDto>> GetOpenAsync(int contractId) =>
            (await RowsAsync(_context.SupervisionFindings.Where(f => f.ContractId == contractId && f.Status == SupervisionFindingStatus.Open)))
                .OrderBy(f => f.RefNumber).ToList();

        private static Task<List<SupervisionFindingFollowUpDto>> FollowUpsAsync(IQueryable<SupervisionFindingFollowUp> query) =>
            query.AsNoTracking().Select(u => new SupervisionFindingFollowUpDto
            {
                Id = u.Id,
                FindingId = u.FindingId,
                RefNumber = u.Finding.RefNumber,
                Description = u.Finding.Description,
                DocumentId = u.DocumentId,
                DocumentNumber = u.Document.Number,
                VisitedAt = u.Document.Visit!.VisitedAt ?? u.Document.DocumentDate,
                Treatment = u.Treatment,
                Evidence = u.Evidence,
                Result = (int)u.Result,
                DueDate = u.DueDate
            }).ToListAsync();

        public async Task<List<SupervisionFindingFollowUpDto>> GetFollowUpsAsync(int findingId) =>
            (await FollowUpsAsync(_context.SupervisionFindingFollowUps.Where(u => u.FindingId == findingId)))
                .OrderBy(u => u.VisitedAt).ThenBy(u => u.DocumentId).ToList();

        public async Task<List<SupervisionFindingFollowUpDto>> GetFollowUpsOfVisitAsync(int documentId) =>
            (await FollowUpsAsync(_context.SupervisionFindingFollowUps.Where(u => u.DocumentId == documentId)))
                .OrderBy(u => u.RefNumber).ToList();

        // ════════════════════ التنبيه الدوري ════════════════════

        public async Task<List<SupervisionOverdueFindingRow>> GetOverdueRowsAsync(DateTime today)
        {
            var day = today.Date;
            return (await _context.SupervisionFindings.AsNoTracking()
                .Where(f => f.Status == SupervisionFindingStatus.Open && f.DueDate != null && f.DueDate < day && f.OverdueNotifiedAt == null
                    && f.Contract.Project.Status == SupervisionProjectStatus.Running
                    && f.Contract.Status != SupervisionContractStatus.FinallyAccepted && f.Contract.Status != SupervisionContractStatus.Terminated
                    && f.Contract.Status != SupervisionContractStatus.Cancelled)
                .Select(f => new
                {
                    f.Id,
                    f.RefNumber,
                    f.DueDate,
                    f.ContractId,
                    f.Contract.Number,
                    f.Contract.Title,
                    f.Contract.Project.BranchId,
                    f.Contract.Project.FollowerUserId,
                    f.Contract.Project.Code,
                    f.Contract.Project.Name
                })
                .ToListAsync())
            .Select(f => new SupervisionOverdueFindingRow(f.Id, f.RefNumber, f.DueDate!.Value, f.ContractId, f.Number, f.Title, f.BranchId, f.FollowerUserId, f.Code, f.Name))
            .ToList();
        }

        public Task MarkOverdueNotifiedAsync(IReadOnlyCollection<int> ids, DateTime at) =>
            MarkAsync(_context.SupervisionFindings.Where(f => ids.Contains(f.Id)), f => f.OverdueNotifiedAt = at);
    }
}
