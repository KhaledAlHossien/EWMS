using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionContractService : SupervisionRepositoryBase, ISupervisionContractService
    {
        public SupervisionContractService(DataContext context) : base(context) { }

        public Task<SupervisionContract?> GetByIdAsync(int id, bool withItems = false)
        {
            var query = _context.SupervisionContracts.Include(c => c.Project).Include(c => c.Contractor).Include(c => c.Tender).AsQueryable();
            if (withItems) query = query.Include(c => c.Items).AsSplitQuery();
            return query.FirstOrDefaultAsync(c => c.Id == id);
        }

        /// <summary>الأسطر وحدها، ثم كل عدد ومجموع باستعلام صغير (للسبب المكتوب في SupervisionDocumentService.GetDtosAsync)</summary>
        private async Task<List<SupervisionContractDto>> RowsAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionContracts.AsNoTracking().Where(c => ids.Contains(c.Id)).Select(c => new SupervisionContractDto
            {
                Id = c.Id,
                ProjectId = c.ProjectId,
                ProjectCode = c.Project.Code,
                ProjectName = c.Project.Name,
                ProjectStatus = (int)c.Project.Status,
                BranchId = c.Project.BranchId,
                ContractorId = c.ContractorId,
                ContractorName = c.Contractor.Name,
                ContractorCompany = c.Contractor.CompanyName,
                TenderId = c.TenderId,
                TenderNumber = c.Tender == null ? null : c.Tender.Number,
                Number = c.Number,
                Title = c.Title,
                Scope = c.Scope,
                Status = (int)c.Status,
                StatusSince = c.StatusSince,
                ClosingReason = c.ClosingReason,
                Currency = (int)c.Currency,
                UsdToSypRate = c.UsdToSypRate,
                Value = c.Value,
                ChangesValue = c.ChangesValue,
                ContractDate = c.ContractDate,
                CertifiedDate = c.CertifiedDate,
                DurationDays = c.DurationDays,
                ExtensionDays = c.ExtensionDays,
                JustifiedDays = c.JustifiedDays,
                // ما يُحسب منه الحد: SupervisionContractSupport.Complete
                ChangeLimit = new SupervisionChangeLimitDto { Increases = c.ChangeIncreases, Decreases = c.ChangeDecreases },
                CommencementDate = c.CommencementDate,
                ActualEndDate = c.ActualEndDate,
                WarrantyStart = c.WarrantyStart,
                WarrantyEnd = c.WarrantyEnd,
                Terms = new SupervisionTermsDto
                {
                    DailyPenaltyPercent = c.DailyPenaltyPercent,
                    PenaltyDoublesEveryDays = c.PenaltyDoublesEveryDays,
                    PenaltyCapPercent = c.PenaltyCapPercent,
                    MaxDelayDays = c.MaxDelayDays,
                    FinalGuaranteePercent = c.FinalGuaranteePercent,
                    RetentionPercent = c.RetentionPercent,
                    ChangeLimitPercent = c.ChangeLimitPercent,
                    WarrantyMonths = c.WarrantyMonths
                },
                PaymentTerms = c.PaymentTerms,
                CreatedByName = c.CreatedBy.FullName,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                RowVersion = c.RowVersion
            }).ToListAsync();
            if (rows.Count == 0) return rows;

            var items = await _context.SupervisionContractItems.Where(i => ids.Contains(i.ContractId)).GroupBy(i => i.ContractId)
                .Select(g => new { g.Key, Count = g.Count(), Total = g.Sum(i => Math.Round((i.Quantity + i.QuantityChange) * i.UnitPrice, 2)) }).ToDictionaryAsync(g => g.Key);
            var guarantees = (await _context.SupervisionGuarantees.AsNoTracking().Where(g => g.ContractId != null && ids.Contains(g.ContractId.Value))
                .Select(g => new { ContractId = g.ContractId!.Value, g.Kind, g.Status, g.Form, g.Currency, g.Amount }).ToListAsync()).ToLookup(g => g.ContractId);
            var documents = await _context.SupervisionDocuments.Where(d => d.ContractId != null && ids.Contains(d.ContractId.Value)).GroupBy(d => d.ContractId!.Value)
                .Select(g => new
                {
                    g.Key,
                    Count = g.Count(),
                    Drafts = g.Count(d => d.Status != SupervisionDocumentStatus.Archived && d.Status != SupervisionDocumentStatus.Cancelled)
                }).ToDictionaryAsync(g => g.Key);
            var files = await _context.SupervisionAttachments.Where(a => a.ContractId != null && ids.Contains(a.ContractId.Value)).GroupBy(a => a.ContractId!.Value)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);

            foreach (var row in rows)
            {
                if (items.TryGetValue(row.Id, out var priced)) (row.ItemsCount, row.ItemsTotal) = (priced.Count, priced.Total);
                if (documents.TryGetValue(row.Id, out var papers)) (row.DocumentsCount, row.DraftDocumentsCount) = (papers.Count, papers.Drafts);
                row.AttachmentsCount = files.GetValueOrDefault(row.Id);
                row.GuaranteesCount = guarantees[row.Id].Count();
                var held = guarantees[row.Id].Where(g => g.Kind == SupervisionGuaranteeKind.Final && g.Status == SupervisionGuaranteeStatus.Held).ToList();
                row.FinalGuaranteeHeld = held.Where(g => (int)g.Currency == row.Currency).Sum(g => g.Amount);
                row.FinalGuaranteeExempt = held.Any(g => g.Form == SupervisionGuaranteeForm.Exemption);
            }
            return rows;
        }

        public async Task<SupervisionContractDto?> GetDtoAsync(int id) => (await RowsAsync([id])).SingleOrDefault();

        public async Task<(List<SupervisionContractDto> Items, int Total)> SearchAsync(SupervisionContractFilterDto filter, int? branchLimit, int page, int pageSize)
        {
            var query = _context.SupervisionContracts.AsQueryable();
            if (branchLimit != null) query = query.Where(c => c.Project.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(c => c.Project.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(c => c.ProjectId == projectId);
            if (filter.ContractorId is int contractorId) query = query.Where(c => c.ContractorId == contractorId);
            if (filter.Status is int status) query = query.Where(c => (int)c.Status == status);
            // مطابق لـ SupervisionDocumentRules.IsSigned
            if (filter.Signed is bool signed)
                query = query.Where(c => (c.Status != SupervisionContractStatus.Preparing && c.Status != SupervisionContractStatus.Cancelled) == signed);
            if (filter.From is DateTime from) query = query.Where(c => c.ContractDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(c => c.ContractDate <= to.Date);
            if (filter.Delayed)
            {
                var today = DateTime.Today;
                query = query.Where(c => c.Status == SupervisionContractStatus.Running && c.CommencementDate!.Value.AddDays(c.DurationDays + c.ExtensionDays) < today);
            }
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(c => (c.Number != null && c.Number.Contains(text)) || c.Title.Contains(text)
                    || c.Contractor.Name.Contains(text) || c.Project.Code.Contains(text) || c.Project.Name.Contains(text));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(c => c.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            return ((await RowsAsync(ids)).OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
        }

        public async Task<List<SupervisionContractItemDto>> GetItemsAsync(int contractId) =>
            (await _context.SupervisionContractItems.AsNoTracking().Where(i => i.ContractId == contractId)
                .Select(i => new SupervisionContractItemDto
                {
                    Id = i.Id,
                    BoqItemId = i.BoqItemId,
                    BoqId = i.BoqItem == null ? null : i.BoqItem.BoqId,
                    BoqVersion = i.BoqItem == null ? null : i.BoqItem.Boq.VersionNumber,
                    SortOrder = i.SortOrder,
                    Code = i.Code,
                    Description = i.Description,
                    Unit = i.Unit,
                    Quantity = i.Quantity,
                    QuantityChange = i.QuantityChange,
                    UnitPrice = i.UnitPrice,
                    BoqQuantity = i.BoqItem == null ? null : i.BoqItem.Quantity
                })
                .ToListAsync())
            .OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToList();

        public async Task<List<SupervisionContractedRow>> GetContractedAsync(int projectId) =>
            (await _context.SupervisionContractItems.AsNoTracking()
                .Where(i => i.Contract.ProjectId == projectId && i.BoqItemId != null
                    && i.Contract.Status != SupervisionContractStatus.Terminated && i.Contract.Status != SupervisionContractStatus.Cancelled)
                .Select(i => new { i.ContractId, i.BoqItem!.BoqId, BoqItemId = i.BoqItemId!.Value, i.BoqItem.Code, Quantity = i.Quantity + i.QuantityChange })
                .ToListAsync())
            .Select(r => new SupervisionContractedRow(r.ContractId, r.BoqId, r.BoqItemId, r.Code, r.Quantity))
            .ToList();

        public Task<bool> NumberExistsAsync(string number, int? excludeId = null) =>
            _context.SupervisionContracts.AnyAsync(c => c.Number == number && c.Id != excludeId);

        public Task<bool> HasSignedSypAsync(int projectId) =>
            _context.SupervisionContracts.AnyAsync(c => c.ProjectId == projectId && c.Currency == SupervisionCurrency.Syp
                && c.Status != SupervisionContractStatus.Preparing && c.Status != SupervisionContractStatus.Cancelled && c.Status != SupervisionContractStatus.Terminated);

        public Task<bool> HasItemsAsync(int contractId) => _context.SupervisionContractItems.AnyAsync(i => i.ContractId == contractId);

        public async Task<bool> HasContentAsync(int contractId) =>
            await _context.SupervisionGuarantees.AnyAsync(g => g.ContractId == contractId)
            || await _context.SupervisionDocuments.AnyAsync(d => d.ContractId == contractId)
            || await _context.SupervisionAttachments.AnyAsync(a => a.ContractId == contractId);

        public async Task<HashSet<int>> GetUsedItemIdsAsync(int contractId, int? exceptChangeId = null) =>
        [
            .. await _context.SupervisionQuantityLines.Where(l => l.ContractItem.ContractId == contractId).Select(l => l.ContractItemId).Distinct().ToListAsync(),
            .. await _context.SupervisionPriceMatchLines.Where(l => l.ContractItem.ContractId == contractId).Select(l => l.ContractItemId).Distinct().ToListAsync(),
            .. await _context.SupervisionVisitChecks.Where(c => c.ContractItem!.ContractId == contractId).Select(c => c.ContractItemId!.Value).Distinct().ToListAsync(),
            .. await _context.SupervisionFindings.Where(f => f.ContractItem!.ContractId == contractId).Select(f => f.ContractItemId!.Value).Distinct().ToListAsync(),
            .. await _context.SupervisionContractChangeLines.Where(l => l.ContractItem!.ContractId == contractId && l.ChangeId != exceptChangeId)
                .Select(l => l.ContractItemId!.Value).Distinct().ToListAsync()
        ];

        public async Task AddAsync(SupervisionContract contract)
        {
            _context.SupervisionContracts.Add(contract);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(SupervisionContract contract, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(contract, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionContract contract)
        {
            _context.SupervisionContracts.Remove(contract);
            await SaveChangesAsync();
        }

        public async Task<List<SupervisionContractTimeRow>> GetTimeRowsAsync() =>
            (await _context.SupervisionContracts.AsNoTracking()
                .Where(c => c.Status == SupervisionContractStatus.Running && c.CommencementDate != null && c.Project.Status == SupervisionProjectStatus.Running
                    && (c.TimeAlertPercent == null || c.TimeAlertPercent < SupervisionRules.PenaltyCapped))
                .Select(c => new
                {
                    c.Id,
                    c.Number,
                    c.Title,
                    c.CommencementDate,
                    DurationDays = c.DurationDays + c.ExtensionDays,
                    c.TimeAlertPercent,
                    c.JustifiedDays,
                    c.DailyPenaltyPercent,
                    c.PenaltyDoublesEveryDays,
                    c.PenaltyCapPercent,
                    c.Project.BranchId,
                    c.Project.FollowerUserId,
                    c.Project.Code,
                    c.Project.Name
                })
                .ToListAsync())
            .Select(c => new SupervisionContractTimeRow(c.Id, c.Number, c.Title, c.CommencementDate!.Value, c.DurationDays, c.TimeAlertPercent,
                c.JustifiedDays, c.DailyPenaltyPercent, c.PenaltyDoublesEveryDays, c.PenaltyCapPercent, c.BranchId, c.FollowerUserId, c.Code, c.Name))
            .ToList();

        public Task MarkTimeAlertAsync(int contractId, int level) =>
            MarkAsync(_context.SupervisionContracts.Where(c => c.Id == contractId), c => c.TimeAlertPercent = level);

        public async Task<List<SupervisionWarrantyRow>> GetWarrantyRowsAsync(DateTime until)
        {
            var day = until.Date;
            return (await _context.SupervisionContracts.AsNoTracking()
                .Where(c => c.Status == SupervisionContractStatus.ProvisionallyAccepted && c.WarrantyEnd != null && c.WarrantyEnd <= day && c.WarrantyAlertAt == null
                    && (c.Project.Status == SupervisionProjectStatus.Running || c.Project.Status == SupervisionProjectStatus.Suspended)
                    // بدأت خطوات استلامه النهائي فلا تذكير بها
                    && !_context.SupervisionDocuments.Any(d => d.ContractId == c.Id && d.Kind == SupervisionDocumentKind.FinalCommittee
                        && d.Status != SupervisionDocumentStatus.Rejected && d.Status != SupervisionDocumentStatus.Cancelled))
                .Select(c => new { c.Id, c.Number, c.Title, c.WarrantyEnd, c.Project.BranchId, c.Project.FollowerUserId, c.Project.Code, c.Project.Name })
                .ToListAsync())
            .Select(c => new SupervisionWarrantyRow(c.Id, c.Number, c.Title, c.WarrantyEnd!.Value, c.BranchId, c.FollowerUserId, c.Code, c.Name))
            .ToList();
        }

        public Task MarkWarrantyAlertAsync(int contractId, DateTime at) =>
            MarkAsync(_context.SupervisionContracts.Where(c => c.Id == contractId), c => c.WarrantyAlertAt = at);

        /// <summary>عقود لم يظهر بدء العمل فيها</summary>
        private IQueryable<SupervisionContract> NotStarted(IQueryable<SupervisionContract> contracts) => contracts
            .Where(c => !_context.SupervisionVisits.Any(v => v.Document.ContractId == c.Id && v.Document.Status != SupervisionDocumentStatus.Cancelled
                    && v.VisitedAt != null && (v.WorksInProgress != null || v.WorkProgressPercent > 0))
                && !_context.SupervisionDocuments.Any(d => d.ContractId == c.Id && d.Kind == SupervisionDocumentKind.QuantityReport
                    && d.Status != SupervisionDocumentStatus.Cancelled && d.DocumentDate >= c.CommencementDate));

        public async Task<List<SupervisionContractStepRow>> GetStepRowsAsync()
        {
            var waiting = _context.SupervisionContracts.AsNoTracking()
                .Where(c => c.Project.Status == SupervisionProjectStatus.Running && (c.StepAlertAt == null || c.StepAlertAt < c.StatusSince));
            var before = waiting.Where(c => c.Status == SupervisionContractStatus.AwaitingCertification || c.Status == SupervisionContractStatus.AwaitingCommencement
                || (c.Status == SupervisionContractStatus.Preparing && (c.TenderId == null || c.Tender!.AwardDeadline == null)));
            var running = NotStarted(waiting.Where(c => c.Status == SupervisionContractStatus.Running));
            return [.. await RowsAsync(before), .. await RowsAsync(running)];

            static async Task<List<SupervisionContractStepRow>> RowsAsync(IQueryable<SupervisionContract> contracts) =>
                await contracts.Select(c => new SupervisionContractStepRow(c.Id, c.Number, c.Title, c.Status, c.StatusSince, c.ContractDate, c.CertifiedDate, c.CommencementDate,
                    c.Project.BranchId, c.Project.FollowerUserId, c.Project.Code, c.Project.Name)).ToListAsync();
        }

        public Task MarkStepAlertAsync(int contractId, DateTime at) =>
            MarkAsync(_context.SupervisionContracts.Where(c => c.Id == contractId), c => c.StepAlertAt = at);

        public async Task<bool> HasStartedAsync(int contractId) => !await NotStarted(_context.SupervisionContracts.Where(c => c.Id == contractId)).AnyAsync();
    }
}
