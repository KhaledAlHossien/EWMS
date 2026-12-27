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
    public class SupervisionGuaranteeService : SupervisionRepositoryBase, ISupervisionGuaranteeService
    {
        public SupervisionGuaranteeService(DataContext context) : base(context) { }

        public Task<SupervisionGuarantee?> GetByIdAsync(int id) =>
            _context.SupervisionGuarantees
                .Include(g => g.Contract!).ThenInclude(c => c.Project)
                .Include(g => g.Contract!).ThenInclude(c => c.Contractor)
                .FirstOrDefaultAsync(g => g.Id == id);

        /// <summary>الأسطر وحدها، ثم عدد مرفقاتها باستعلام صغير (للسبب المكتوب في SupervisionDocumentService.GetDtosAsync)</summary>
        private async Task<List<SupervisionGuaranteeDto>> RowsAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionGuarantees.AsNoTracking().Where(g => ids.Contains(g.Id)).Select(g => new SupervisionGuaranteeDto
            {
                Id = g.Id,
                ContractId = g.ContractId ?? 0,
                ContractNumber = g.Contract!.Number,
                ContractTitle = g.Contract.Title,
                ContractStatus = (int)g.Contract.Status,
                ContractorName = g.Contract.Contractor.Name,
                ProjectId = g.Contract.ProjectId,
                ProjectCode = g.Contract.Project.Code,
                ProjectName = g.Contract.Project.Name,
                ProjectStatus = (int)g.Contract.Project.Status,
                BranchId = g.Contract.Project.BranchId,
                Kind = (int)g.Kind,
                Form = (int)g.Form,
                Number = g.Number,
                BankName = g.BankName,
                Amount = g.Amount,
                Currency = (int)g.Currency,
                IssueDate = g.IssueDate,
                ExpiryDate = g.ExpiryDate,
                Status = (int)g.Status,
                DecisionDate = g.DecisionDate,
                DecisionReason = g.DecisionReason,
                DecidedByName = g.DecidedBy == null ? null : g.DecidedBy.FullName,
                CreatedByName = g.CreatedBy.FullName,
                CreatedAt = g.CreatedAt,
                UpdatedAt = g.UpdatedAt,
                RowVersion = g.RowVersion
            }).ToListAsync();

            var files = await _context.SupervisionAttachments.Where(a => a.GuaranteeId != null && ids.Contains(a.GuaranteeId.Value)).GroupBy(a => a.GuaranteeId!.Value)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            foreach (var row in rows) row.AttachmentsCount = files.GetValueOrDefault(row.Id);
            return rows;
        }

        public async Task<SupervisionGuaranteeDto?> GetDtoAsync(int id) => (await RowsAsync([id])).SingleOrDefault();

        public async Task<(List<SupervisionGuaranteeDto> Items, int Total)> SearchAsync(SupervisionGuaranteeFilterDto filter, int? branchLimit, DateTime today, int page, int pageSize)
        {
            var query = _context.SupervisionGuarantees.Where(g => g.ContractId != null);
            if (branchLimit != null) query = query.Where(g => g.Contract!.Project.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(g => g.Contract!.Project.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(g => g.Contract!.ProjectId == projectId);
            if (filter.ContractId is int contractId) query = query.Where(g => g.ContractId == contractId);
            if (filter.Status is int status) query = query.Where(g => (int)g.Status == status);
            if (filter.Kind is int kind) query = query.Where(g => (int)g.Kind == kind);
            if (filter.ExpiringWithinDays is int days)
            {
                var limit = today.Date.AddDays(Math.Clamp(days, 0, 3650));
                query = query.Where(g => g.Status == SupervisionGuaranteeStatus.Held && g.ExpiryDate != null && g.ExpiryDate <= limit);
            }
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(g => (g.Number != null && g.Number.Contains(text)) || (g.BankName != null && g.BankName.Contains(text))
                    || g.Contract!.Contractor.Name.Contains(text) || g.Contract.Project.Code.Contains(text));
            }

            var total = await query.CountAsync();
            // القريبة من الانتهاء بترتيب انتهائها، وغيرها الأحدث أولاً
            var ordered = filter.ExpiringWithinDays != null
                ? query.OrderBy(g => g.ExpiryDate).ThenBy(g => g.Id)
                : query.OrderByDescending(g => g.CreatedAt).ThenByDescending(g => g.Id);
            var ids = await ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(g => g.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            return ((await RowsAsync(ids)).OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
        }

        public Task<bool> HasFilesAsync(int id) => _context.SupervisionAttachments.AnyAsync(a => a.GuaranteeId == id);

        public async Task AddAsync(SupervisionGuarantee guarantee)
        {
            _context.SupervisionGuarantees.Add(guarantee);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(SupervisionGuarantee guarantee, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(guarantee, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionGuarantee guarantee)
        {
            _context.SupervisionGuarantees.Remove(guarantee);
            await SaveChangesAsync();
        }

        public async Task<List<SupervisionGuaranteeAlertRow>> GetAlertRowsAsync() =>
            (await _context.SupervisionGuarantees.AsNoTracking()
                .Where(g => g.Status == SupervisionGuaranteeStatus.Held && g.ExpiryDate != null && g.SecondAlertAt == null
                    && g.Contract!.Project.Status != SupervisionProjectStatus.Cancelled)
                .Select(g => new
                {
                    g.Id,
                    g.Contract!.ProjectId,
                    g.Contract.Project.BranchId,
                    ProjectCode = g.Contract.Project.Code,
                    ProjectName = g.Contract.Project.Name,
                    g.Contract.Project.FollowerUserId,
                    g.Kind,
                    g.Form,
                    g.Number,
                    Contractor = g.Contract.Contractor.Name,
                    ExpiryDate = g.ExpiryDate!.Value,
                    g.FirstAlertAt,
                    g.SecondAlertAt
                })
                .ToListAsync())
            .Select(g => new SupervisionGuaranteeAlertRow(g.Id, g.ProjectId, g.BranchId, g.ProjectCode, g.ProjectName, g.FollowerUserId,
                SupervisionRules.GuaranteeLabel(g.Kind, g.Form, g.Number, g.Contractor), g.ExpiryDate, g.FirstAlertAt, g.SecondAlertAt))
            .ToList();

        public Task MarkAlertsAsync(int id, DateTime? first, DateTime? second) =>
            MarkAsync(_context.SupervisionGuarantees.Where(g => g.Id == id), g =>
            {
                g.FirstAlertAt = first ?? g.FirstAlertAt;
                g.SecondAlertAt = second ?? g.SecondAlertAt;
            });
    }
}
