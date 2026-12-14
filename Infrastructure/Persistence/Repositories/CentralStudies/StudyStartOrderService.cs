using Application.DTOs.Request.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    public class StudyStartOrderService : StudyRepositoryBase, IStudyStartOrderService
    {
        public StudyStartOrderService(DataContext context) : base(context) { }

        private IQueryable<StudyStartOrder> WithDetails() => _context.StudyStartOrders
            .Include(o => o.Response).ThenInclude(r => r.Assignment).ThenInclude(a => a.Request).ThenInclude(q => q.Branch)
            .Include(o => o.Response).ThenInclude(r => r.Assignment).ThenInclude(a => a.Request).ThenInclude(q => q.StudyBranch)
            .Include(o => o.DiwanTransaction)
            .Include(o => o.CompetentDepartment)
            .Include(o => o.ProjectManager)
            .Include(o => o.CreatedBy)
            .Include(o => o.Engineers).ThenInclude(e => e.Engineer)
            .Include(o => o.Engineers).ThenInclude(e => e.Discipline)
            .Include(o => o.Resources)
            .Include(o => o.Project)
            .AsSplitQuery();

        public async Task<StudyStartOrder?> GetByIdAsync(int id) =>
            await WithDetails().FirstOrDefaultAsync(o => o.Id == id);

        public async Task<(List<StudyStartOrder> Items, int Total)> SearchAsync(
            StudyDocumentFilterDto filter, int? branchLimit, int page, int pageSize)
        {
            var query = _context.StudyStartOrders.AsQueryable();
            if (branchLimit != null) query = query.Where(o => o.Response.Assignment.Request.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(o => o.Response.Assignment.Request.BranchId == branchId);
            if (filter.Status is int status) query = query.Where(o => (int)o.Status == status);
            if (filter.From is DateTime from) query = query.Where(o => o.OrderDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(o => o.OrderDate <= to.Date);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(o => o.OrderNumber.Contains(text)
                                         || (o.Response.Assignment.ProjectCode != null && o.Response.Assignment.ProjectCode.Contains(text))
                                         || o.Response.Assignment.Request.MainBeneficiary.Contains(text));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(o => o.Id).ToListAsync();
            var items = await WithDetails().Where(o => ids.Contains(o.Id)).AsNoTracking().ToListAsync();
            return (items.OrderBy(o => ids.IndexOf(o.Id)).ToList(), total);
        }

        public async Task<bool> ExistsForResponseAsync(int responseId) =>
            await _context.StudyStartOrders.AnyAsync(o => o.ResponseId == responseId);

        public async Task<StudyStartOrder> AddAsync(StudyStartOrder order)
        {
            _context.StudyStartOrders.Add(order);
            await SaveChangesAsync();
            return order;
        }

        public async Task UpdateAsync(StudyStartOrder order, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(order, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task CancelAsync(StudyStartOrder order, StudyActivityLog activity, CancellationToken ct)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            await LockStartOrderStatusAsync(order.Id, ct);
            if (await _context.StudyProjects.AnyAsync(p => p.StartOrderId == order.Id && p.Status != StudyProjectStatus.Cancelled, ct))
                throw new InvalidOperationException("لأمر البدء مشروع قائم — ألغِ المشروع أولاً");

            order.Status = StudyDocumentStatus.Cancelled;
            order.UpdatedAt = DateTime.Now;
            _context.StudyActivityLogs.Add(activity);
            await SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        public async Task DeleteAsync(StudyStartOrder order)
        {
            _context.StudyStartOrders.Remove(order);
            await SaveChangesAsync();
        }
    }
}
