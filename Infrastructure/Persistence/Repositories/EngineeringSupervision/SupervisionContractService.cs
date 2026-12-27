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
            var query = _context.SupervisionContracts.Include(c => c.Project).Include(c => c.Contractor).AsQueryable();
            if (withItems) query = query.Include(c => c.Items).AsSplitQuery();
            return query.FirstOrDefaultAsync(c => c.Id == id);
        }

        private IQueryable<SupervisionContractDto> Rows(IQueryable<SupervisionContract> query) =>
            query.AsNoTracking().Select(c => new SupervisionContractDto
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
                Number = c.Number,
                Title = c.Title,
                Scope = c.Scope,
                Status = (int)c.Status,
                ClosingReason = c.ClosingReason,
                Currency = (int)c.Currency,
                UsdToSypRate = c.UsdToSypRate,
                Value = c.Value,
                ContractDate = c.ContractDate,
                CertifiedDate = c.CertifiedDate,
                DurationDays = c.DurationDays,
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
                ItemsCount = c.Items.Count,
                ItemsTotal = c.Items.Any() ? c.Items.Sum(i => Math.Round(i.Quantity * i.UnitPrice, 2)) : null,
                GuaranteesCount = c.Guarantees.Count,
                AttachmentsCount = _context.SupervisionAttachments.Count(a => a.ContractId == c.Id),
                DocumentsCount = _context.SupervisionDocuments.Count(d => d.ContractId == c.Id),
                DraftDocumentsCount = _context.SupervisionDocuments.Count(d => d.ContractId == c.Id && d.Status == SupervisionDocumentStatus.Draft),
                FinalGuaranteeHeld = c.Guarantees
                    .Where(g => g.Kind == SupervisionGuaranteeKind.Final && g.Status == SupervisionGuaranteeStatus.Held && g.Currency == c.Currency)
                    .Sum(g => g.Amount),
                FinalGuaranteeExempt = c.Guarantees.Any(g => g.Kind == SupervisionGuaranteeKind.Final
                    && g.Status == SupervisionGuaranteeStatus.Held && g.Form == SupervisionGuaranteeForm.Exemption),
                CreatedByName = c.CreatedBy.FullName,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                RowVersion = c.RowVersion
            });

        public Task<SupervisionContractDto?> GetDtoAsync(int id) =>
            Rows(_context.SupervisionContracts.Where(c => c.Id == id)).FirstOrDefaultAsync();

        public async Task<(List<SupervisionContractDto> Items, int Total)> SearchAsync(SupervisionContractFilterDto filter, int? branchLimit, int page, int pageSize)
        {
            var query = _context.SupervisionContracts.AsQueryable();
            if (branchLimit != null) query = query.Where(c => c.Project.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(c => c.Project.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(c => c.ProjectId == projectId);
            if (filter.ContractorId is int contractorId) query = query.Where(c => c.ContractorId == contractorId);
            if (filter.Status is int status) query = query.Where(c => (int)c.Status == status);
            if (filter.From is DateTime from) query = query.Where(c => c.ContractDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(c => c.ContractDate <= to.Date);
            if (filter.Delayed)
            {
                var today = DateTime.Today;
                query = query.Where(c => c.Status == SupervisionContractStatus.Running && c.CommencementDate!.Value.AddDays(c.DurationDays) < today);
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
            var rows = await Rows(_context.SupervisionContracts.Where(c => ids.Contains(c.Id))).ToListAsync();
            return (rows.OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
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
                    UnitPrice = i.UnitPrice,
                    BoqQuantity = i.BoqItem == null ? null : i.BoqItem.Quantity
                })
                .ToListAsync())
            .OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToList();

        public async Task<List<SupervisionContractedRow>> GetContractedAsync(int projectId) =>
            (await _context.SupervisionContractItems.AsNoTracking()
                .Where(i => i.Contract.ProjectId == projectId && i.BoqItemId != null
                    && i.Contract.Status != SupervisionContractStatus.Terminated && i.Contract.Status != SupervisionContractStatus.Cancelled)
                .Select(i => new { i.ContractId, i.BoqItem!.BoqId, BoqItemId = i.BoqItemId!.Value, i.BoqItem.Code, i.Quantity })
                .ToListAsync())
            .Select(r => new SupervisionContractedRow(r.ContractId, r.BoqId, r.BoqItemId, r.Code, r.Quantity))
            .ToList();

        public Task<bool> NumberExistsAsync(string number, int? excludeId = null) =>
            _context.SupervisionContracts.AnyAsync(c => c.Number == number && c.Id != excludeId);

        public async Task<bool> HasContentAsync(int contractId) =>
            await _context.SupervisionGuarantees.AnyAsync(g => g.ContractId == contractId)
            || await _context.SupervisionDocuments.AnyAsync(d => d.ContractId == contractId)
            || await _context.SupervisionAttachments.AnyAsync(a => a.ContractId == contractId);

        public async Task<HashSet<int>> GetUsedItemIdsAsync(int contractId) =>
        [
            .. await _context.SupervisionQuantityLines.Where(l => l.ContractItem.ContractId == contractId).Select(l => l.ContractItemId).Distinct().ToListAsync(),
            .. await _context.SupervisionVisitChecks.Where(c => c.ContractItem!.ContractId == contractId).Select(c => c.ContractItemId!.Value).Distinct().ToListAsync(),
            .. await _context.SupervisionFindings.Where(f => f.ContractItem!.ContractId == contractId).Select(f => f.ContractItemId!.Value).Distinct().ToListAsync()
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
                    && (c.TimeAlertPercent == null || c.TimeAlertPercent < SupervisionRules.TimeOver))
                .Select(c => new
                {
                    c.Id,
                    c.Number,
                    c.Title,
                    c.CommencementDate,
                    c.DurationDays,
                    c.TimeAlertPercent,
                    c.Project.BranchId,
                    c.Project.FollowerUserId,
                    c.Project.Code,
                    c.Project.Name
                })
                .ToListAsync())
            .Select(c => new SupervisionContractTimeRow(c.Id, c.Number, c.Title, c.CommencementDate!.Value, c.DurationDays, c.TimeAlertPercent,
                c.BranchId, c.FollowerUserId, c.Code, c.Name))
            .ToList();

        public Task MarkTimeAlertAsync(int contractId, int level) =>
            MarkAsync(_context.SupervisionContracts.Where(c => c.Id == contractId), c => c.TimeAlertPercent = level);
    }
}
