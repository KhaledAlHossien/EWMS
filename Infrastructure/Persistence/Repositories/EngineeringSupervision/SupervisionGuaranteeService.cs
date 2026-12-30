using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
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
                .Include(g => g.Bid!.Tender.Project).Include(g => g.Bid!.Contractor)
                .FirstOrDefaultAsync(g => g.Id == id);

        /// <summary>الأسطر وحدها، ثم عدد مرفقاتها باستعلام صغير (للسبب المكتوب في SupervisionDocumentService.GetDtosAsync)</summary>
        private async Task<List<SupervisionGuaranteeDto>> RowsAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionGuarantees.AsNoTracking().Where(g => ids.Contains(g.Id)).Select(g => new SupervisionGuaranteeDto
            {
                Id = g.Id,
                ContractId = g.ContractId,
                ContractNumber = g.Contract == null ? null : g.Contract.Number,
                ContractTitle = g.Contract == null ? null : g.Contract.Title,
                ContractStatus = g.Contract == null ? null : (int?)g.Contract.Status,
                BidId = g.BidId,
                BidStatus = g.Bid == null ? null : (int?)g.Bid.Status,
                TenderId = g.Bid == null ? null : g.Bid.TenderId,
                TenderNumber = g.Bid == null ? null : g.Bid.Tender.Number,
                TenderTitle = g.Bid == null ? null : g.Bid.Tender.Title,
                TenderStatus = g.Bid == null ? null : (int?)g.Bid.Tender.Status,
                ContractorName = g.Contract == null ? g.Bid!.Contractor.Name : g.Contract.Contractor.Name,
                ProjectId = g.Contract == null ? g.Bid!.Tender.ProjectId : g.Contract.ProjectId,
                ProjectCode = g.Contract == null ? g.Bid!.Tender.Project.Code : g.Contract.Project.Code,
                ProjectName = g.Contract == null ? g.Bid!.Tender.Project.Name : g.Contract.Project.Name,
                ProjectStatus = (int)(g.Contract == null ? g.Bid!.Tender.Project.Status : g.Contract.Project.Status),
                BranchId = g.Contract == null ? g.Bid!.Tender.Project.BranchId : g.Contract.Project.BranchId,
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

        // متى تنتهي الحاجة إلى تأمين: من القاعدتين نفسيهما اللتين تحسب بهما اللوحة (SupervisionDeadlineRules.IsReleasable)
        private static readonly SupervisionContractStatus[] ClosedContracts = [.. Enum.GetValues<SupervisionContractStatus>().Where(SupervisionRules.IsClosed)];
        private static readonly SupervisionTenderStatus[] ClosedTenders = [.. Enum.GetValues<SupervisionTenderStatus>().Where(SupervisionTenderRules.IsClosed)];
        private static readonly SupervisionBidStatus[] OutOfRace =
            [.. Enum.GetValues<SupervisionBidStatus>().Where(b => !SupervisionTenderRules.StillCompeting(SupervisionTenderStatus.Receiving, b))];

        public async Task<(List<SupervisionGuaranteeDto> Items, int Total)> SearchAsync(SupervisionGuaranteeFilterDto filter, int? branchLimit, DateTime today, int page, int pageSize)
        {
            var all = _context.SupervisionGuarantees.AsQueryable();
            if (filter.ContractId is int contractId) all = all.Where(g => g.ContractId == contractId);
            if (filter.TenderId is int tenderId) all = all.Where(g => g.Bid!.TenderId == tenderId);
            if (filter.BidId is int bidId) all = all.Where(g => g.BidId == bidId);
            if (filter.Status is int status) all = all.Where(g => (int)g.Status == status);
            if (filter.Kind is int kind) all = all.Where(g => (int)g.Kind == kind);
            if (filter.Currency is int currency) all = all.Where(g => (int)g.Currency == currency);
            if (filter.Expired is bool expired)
            {
                var day = today.Date;
                all = all.Where(g => g.Status == SupervisionGuaranteeStatus.Held && (g.ExpiryDate != null && g.ExpiryDate < day) == expired);
            }
            if (filter.ExpiringWithinDays is int days)
            {
                var limit = today.Date.AddDays(Math.Clamp(days, 0, 3650));
                all = all.Where(g => g.Status == SupervisionGuaranteeStatus.Held && g.ExpiryDate != null && g.ExpiryDate <= limit);
            }

            // تأمينات العقود وتأمينات العروض كل منها من طريقه إلى المشروع ثم تُجمعان: شرط «عقد أو عرض» واحد يربط الجداول كلها ويطلب أضعاف الذاكرة
            var ofContracts = all.Join(_context.SupervisionContracts, g => g.ContractId, c => (int?)c.Id, (g, c) => new { Guarantee = g, Contract = c });
            var ofBids = all.Join(_context.SupervisionBids, g => g.BidId, b => (int?)b.Id, (g, b) => new { Guarantee = g, Bid = b });
            foreach (var branch in new[] { branchLimit, filter.BranchId }.OfType<int>())
            {
                ofContracts = ofContracts.Where(x => x.Contract.Project.BranchId == branch);
                ofBids = ofBids.Where(x => x.Bid.Tender.Project.BranchId == branch);
            }
            if (filter.ProjectId is int projectId)
            {
                ofContracts = ofContracts.Where(x => x.Contract.ProjectId == projectId);
                ofBids = ofBids.Where(x => x.Bid.Tender.ProjectId == projectId);
            }
            if (filter.Releasable is bool releasable)
            {
                ofContracts = ofContracts.Where(x => x.Guarantee.Status == SupervisionGuaranteeStatus.Held && ClosedContracts.Contains(x.Contract.Status) == releasable);
                ofBids = ofBids.Where(x => x.Guarantee.Status == SupervisionGuaranteeStatus.Held
                    && (ClosedTenders.Contains(x.Bid.Tender.Status) || OutOfRace.Contains(x.Bid.Status)) == releasable);
            }
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                // كل حقل بحث باستعلام صغير وحده وتُجمع النتائج هنا (أرقام وتواريخ فقط): استعلام واحد لها كلها يحجز ذاكرة لكل ربط فيه
                var text = filter.Search.Trim();
                var paths = new[]
                {
                    ofContracts.Where(x => (x.Guarantee.Number != null && x.Guarantee.Number.Contains(text)) || (x.Guarantee.BankName != null && x.Guarantee.BankName.Contains(text))).Select(x => x.Guarantee),
                    ofContracts.Where(x => x.Contract.Contractor.Name.Contains(text)).Select(x => x.Guarantee),
                    ofContracts.Where(x => x.Contract.Project.Code.Contains(text)).Select(x => x.Guarantee),
                    ofBids.Where(x => (x.Guarantee.Number != null && x.Guarantee.Number.Contains(text)) || (x.Guarantee.BankName != null && x.Guarantee.BankName.Contains(text))).Select(x => x.Guarantee),
                    ofBids.Where(x => x.Bid.Contractor.Name.Contains(text)).Select(x => x.Guarantee),
                    ofBids.Where(x => x.Bid.Tender.Project.Code.Contains(text)).Select(x => x.Guarantee),
                    ofBids.Where(x => x.Bid.Tender.Number.Contains(text)).Select(x => x.Guarantee)
                };
                var found = new Dictionary<int, (DateTime CreatedAt, DateTime? ExpiryDate)>();
                foreach (var path in paths)
                    foreach (var row in await path.Select(g => new { g.Id, g.CreatedAt, g.ExpiryDate }).ToListAsync())
                        found[row.Id] = (row.CreatedAt, row.ExpiryDate);

                var sorted = filter.ExpiringWithinDays != null
                    ? found.OrderBy(x => x.Value.ExpiryDate).ThenBy(x => x.Key)
                    : found.OrderByDescending(x => x.Value.CreatedAt).ThenByDescending(x => x.Key);
                return (await PageAsync(sorted.Skip((page - 1) * pageSize).Take(pageSize).Select(x => x.Key).ToList()), found.Count);
            }

            var query = ofContracts.Select(x => new { x.Guarantee.Id, x.Guarantee.CreatedAt, x.Guarantee.ExpiryDate })
                .Concat(ofBids.Select(x => new { x.Guarantee.Id, x.Guarantee.CreatedAt, x.Guarantee.ExpiryDate }));

            var total = await query.CountAsync();
            // القريبة من الانتهاء بترتيب انتهائها، وغيرها الأحدث أولاً
            var ordered = filter.ExpiringWithinDays != null
                ? query.OrderBy(g => g.ExpiryDate).ThenBy(g => g.Id)
                : query.OrderByDescending(g => g.CreatedAt).ThenByDescending(g => g.Id);
            return (await PageAsync(await ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(g => g.Id).ToListAsync()), total);
        }

        // صفوف الصفحة بترتيب أرقامها
        private async Task<List<SupervisionGuaranteeDto>> PageAsync(List<int> ids) =>
            ids.Count == 0 ? [] : (await RowsAsync(ids)).OrderBy(r => ids.IndexOf(r.Id)).ToList();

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
                .Where(g => g.Status == SupervisionGuaranteeStatus.Held && g.ExpiryDate != null && g.SecondAlertAt == null)
                .Select(g => new
                {
                    g.Id,
                    Project = g.Contract == null ? g.Bid!.Tender.Project : g.Contract.Project,
                    Contractor = g.Contract == null ? g.Bid!.Contractor.Name : g.Contract.Contractor.Name,
                    g.Kind,
                    g.Form,
                    g.Number,
                    g.ExpiryDate,
                    g.FirstAlertAt,
                    g.SecondAlertAt
                })
                .Where(g => g.Project.Status != SupervisionProjectStatus.Cancelled)
                .Select(g => new
                {
                    g.Id,
                    ProjectId = g.Project.Id,
                    g.Project.BranchId,
                    ProjectCode = g.Project.Code,
                    ProjectName = g.Project.Name,
                    g.Project.FollowerUserId,
                    g.Kind,
                    g.Form,
                    g.Number,
                    g.Contractor,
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
