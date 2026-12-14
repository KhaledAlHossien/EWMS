using System.Linq.Expressions;
using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using Application.Interfaces.Maintenance;
using Domain.Entities.Maintenance;
using Domain.Enums.Maintenance;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.Maintenance
{
    public class MaintenanceRequestService : IMaintenanceRequestService
    {
        private readonly DataContext _context;

        public MaintenanceRequestService(DataContext context)
        {
            _context = context;
        }

        private IQueryable<MaintenanceRequest> WithDetails() => _context.MaintenanceRequests
            .Include(r => r.User)
            .Include(r => r.Department)
            .Include(r => r.ClientUser).ThenInclude(u => u!.Department)
            .Include(r => r.DeviceMaintenance).ThenInclude(d => d.DeviceType)
            .Include(r => r.DeviceMaintenance).ThenInclude(d => d.DeviceCompany)
            .Include(r => r.DamageType)
            .Include(r => r.MaintenanceRequestStatus)
            .Include(r => r.DeliverySigner);

        public async Task<MaintenanceRequest?> GetByIdAsync(int id) =>
            await WithDetails().FirstOrDefaultAsync(r => r.Id == id);

        public async Task<(List<MaintenanceRequest> Items, int TotalCount)> SearchAsync(
            Expression<Func<MaintenanceRequest, bool>> scope,
            MaintenanceRequestFilterDto filter,
            int page,
            int pageSize)
        {
            var query = _context.MaintenanceRequests.Where(scope);

            if (filter.DeviceMaintenanceId is int deviceId)
                query = query.Where(r => r.DeviceMaintenanceId == deviceId);

            // بيانات الجهاز في DeviceMaintenances: "يبدأ بـ" تُترجم إلى LIKE 'x%' فتستخدم فهرسه (Index Seek) ثم تُربط بالطلبات
            if (!string.IsNullOrWhiteSpace(filter.SerialNumber))
            {
                var serial = filter.SerialNumber.Trim();
                query = query.Where(r => r.DeviceMaintenance.SerialNumber.StartsWith(serial));
            }

            if (!string.IsNullOrWhiteSpace(filter.Model))
            {
                var model = filter.Model.Trim();
                query = query.Where(r => r.DeviceMaintenance.Model.StartsWith(model));
            }

            // الاسم قد يُكتب من وسطه (مثل الكنية) فنبحث بـ"يحتوي" — يمسح فهرس الاسم بدل الجدول كاملاً
            if (!string.IsNullOrWhiteSpace(filter.ClientName))
            {
                var clientName = filter.ClientName.Trim();
                query = query.Where(r => r.ClientName.Contains(clientName));
            }

            if (filter.DeviceCompanyId is int companyId)
                query = query.Where(r => r.DeviceMaintenance.DeviceCompanyId == companyId);

            if (filter.TechnicianId is int technicianId)
                query = query.Where(r => r.UserId == technicianId);

            if (filter.DeviceTypeId is int deviceTypeId)
                query = query.Where(r => r.DeviceMaintenance.DeviceTypeId == deviceTypeId);

            if (filter.DamageTypeId is int damageTypeId)
                query = query.Where(r => r.DamageTypeId == damageTypeId);

            if (filter.StatusId is int statusId)
                query = query.Where(r => r.MaintenanceRequestStatusId == statusId);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(r => r.User)
                .Include(r => r.Department)
                .Include(r => r.DeviceMaintenance).ThenInclude(d => d.DeviceType)
                .Include(r => r.DeviceMaintenance).ThenInclude(d => d.DeviceCompany)
                .Include(r => r.DamageType)
                .Include(r => r.MaintenanceRequestStatus)
                .AsNoTracking()
                .ToListAsync();

            return (items, total);
        }

        public async Task<List<TechnicianOptionDto>> GetTechniciansAsync(Expression<Func<MaintenanceRequest, bool>> scope)
        {
            var rows = await _context.MaintenanceRequests
                .Where(scope)
                .Select(r => new { r.UserId, r.User.FullName })
                .Distinct()
                .ToListAsync();

            return rows
                .OrderBy(r => r.FullName)
                .Select(r => new TechnicianOptionDto { Id = r.UserId, FullName = r.FullName })
                .ToList();
        }

        public async Task<MaintenanceRequest> AddAsync(MaintenanceRequest request)
        {
            var result = await _context.MaintenanceRequests.AddAsync(request);
            await _context.SaveChangesAsync();
            return result.Entity;
        }

        public async Task<bool> UpdateAsync(MaintenanceRequest request)
        {
            // الطلب محمَّل ومتتبَّع مع علاقاته — Update() كان سيعلّم الموظف والقسم... كمعدَّلين أيضاً
            if (_context.Entry(request).State == EntityState.Detached)
                _context.MaintenanceRequests.Update(request);

            return (await _context.SaveChangesAsync()) > 0;
        }

        public async Task<bool> DeleteAsync(MaintenanceRequest request)
        {
            _context.MaintenanceRequests.Remove(request);
            return (await _context.SaveChangesAsync()) > 0;
        }

        public async Task<List<MaintenanceRequest>> GetForClientAsync(int clientUserId, int take) =>
            await WithDetails().AsNoTracking()
                .Where(r => r.ClientUserId == clientUserId)
                .OrderByDescending(r => r.CreatedAt)
                .Take(take)
                .ToListAsync();

        private IQueryable<MaintenanceTransferRequest> TransfersWithDetails() => _context.MaintenanceTransferRequests
            .Include(t => t.MaintenanceRequest)
            .Include(t => t.RequestedBy)
            .Include(t => t.SuggestedUser)
            .Include(t => t.DecidedBy)
            .Include(t => t.NewUser);

        public async Task AddTransferAsync(MaintenanceTransferRequest transfer)
        {
            await _context.MaintenanceTransferRequests.AddAsync(transfer);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
            {
                // الفهرس الفريد (طلب معلّق واحد لكل طلب صيانة) منع طلبين في اللحظة نفسها
                throw new InvalidOperationException("يوجد طلب تحويل بانتظار قرار رئيس القسم لهذا الطلب");
            }
        }

        public async Task UpdateTransferAsync(MaintenanceTransferRequest transfer)
        {
            if (_context.Entry(transfer).State == EntityState.Detached) _context.MaintenanceTransferRequests.Update(transfer);
            await _context.SaveChangesAsync();
        }

        public async Task<MaintenanceTransferRequest?> GetTransferAsync(int transferId) =>
            await TransfersWithDetails().FirstOrDefaultAsync(t => t.Id == transferId);

        public async Task<MaintenanceTransferRequest?> GetPendingTransferAsync(int requestId) =>
            await TransfersWithDetails().AsNoTracking()
                .FirstOrDefaultAsync(t => t.MaintenanceRequestId == requestId && t.Status == MaintenanceTransferStatus.Pending);

        public async Task<List<MaintenanceTransferRequest>> GetPendingTransfersAsync(int? departmentId) =>
            await TransfersWithDetails().AsNoTracking()
                .Where(t => t.Status == MaintenanceTransferStatus.Pending
                         && (departmentId == null || t.MaintenanceRequest.DepartmentId == departmentId))
                .OrderBy(t => t.CreatedAt)
                .ToListAsync();

        public async Task AddActivityAsync(MaintenanceRequestActivity activity)
        {
            await _context.MaintenanceRequestActivities.AddAsync(activity);
            await _context.SaveChangesAsync();
        }

        public async Task<List<MaintenanceRequestActivity>> GetActivitiesAsync(int requestId) =>
            await _context.MaintenanceRequestActivities
                .Where(a => a.MaintenanceRequestId == requestId)
                .Include(a => a.User)
                .OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .AsNoTracking()
                .ToListAsync();

        public async Task<MaintenanceStatsDto> GetStatsAsync(Expression<Func<MaintenanceRequest, bool>> scope)
        {
            var query = _context.MaintenanceRequests.Where(scope);

            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var sixMonthsStart = monthStart.AddMonths(-5);

            var stats = new MaintenanceStatsDto
            {
                TotalRequests = await query.CountAsync(),
                RequestsThisMonth = await query.CountAsync(r => r.CreatedAt >= monthStart),

                AverageRepairHours = await query
                    .Where(r => r.StartedAt != null && r.CompletedAt != null)
                    .AverageAsync(r => (double?)EF.Functions.DateDiffMinute(r.StartedAt!.Value, r.CompletedAt!.Value)) / 60.0,

                ByStatus = await query
                    .GroupBy(r => new { r.MaintenanceRequestStatusId, r.MaintenanceRequestStatus.Name, r.MaintenanceRequestStatus.Color })
                    .Select(g => new MaintenanceCountDto { Id = g.Key.MaintenanceRequestStatusId, Name = g.Key.Name, Color = g.Key.Color, Count = g.Count() })
                    .ToListAsync(),

                ByTechnician = await query
                    .GroupBy(r => new { r.UserId, r.User.FullName })
                    .Select(g => new MaintenanceCountDto { Id = g.Key.UserId, Name = g.Key.FullName, Count = g.Count() })
                    .ToListAsync(),

                ByDamageType = await query
                    .GroupBy(r => new { r.DamageTypeId, r.DamageType.Name })
                    .Select(g => new MaintenanceCountDto { Id = g.Key.DamageTypeId, Name = g.Key.Name, Count = g.Count() })
                    .ToListAsync(),

                ByDeviceType = await query
                    .GroupBy(r => new { r.DeviceMaintenance.DeviceTypeId, r.DeviceMaintenance.DeviceType.Name })
                    .Select(g => new MaintenanceCountDto { Id = g.Key.DeviceTypeId, Name = g.Key.Name, Count = g.Count() })
                    .ToListAsync(),

                ByCompany = await query
                    .GroupBy(r => new { r.DeviceMaintenance.DeviceCompanyId, r.DeviceMaintenance.DeviceCompany.Name })
                    .Select(g => new MaintenanceCountDto { Id = g.Key.DeviceCompanyId, Name = g.Key.Name, Count = g.Count() })
                    .ToListAsync()
            };

            // آخر 6 أشهر — الأشهر الخالية تظهر بصفر
            var monthly = await query
                .Where(r => r.CreatedAt >= sixMonthsStart)
                .GroupBy(r => new { r.CreatedAt.Year, r.CreatedAt.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                .ToListAsync();

            for (var i = 0; i < 6; i++)
            {
                var month = sixMonthsStart.AddMonths(i);
                stats.Monthly.Add(new MaintenanceMonthDto
                {
                    Year = month.Year,
                    Month = month.Month,
                    Count = monthly.FirstOrDefault(m => m.Year == month.Year && m.Month == month.Month)?.Count ?? 0
                });
            }

            stats.ByStatus = stats.ByStatus.OrderByDescending(x => x.Count).ToList();
            stats.ByTechnician = stats.ByTechnician.OrderByDescending(x => x.Count).ToList();
            stats.ByDamageType = stats.ByDamageType.OrderByDescending(x => x.Count).ToList();
            stats.ByDeviceType = stats.ByDeviceType.OrderByDescending(x => x.Count).ToList();
            stats.ByCompany = stats.ByCompany.OrderByDescending(x => x.Count).ToList();

            return stats;
        }

        // سجل الطلبات يرتبط بالموظف أيضاً (Restrict)
        public async Task<bool> ExistsForUserAsync(int userId) =>
            await _context.MaintenanceRequests.AnyAsync(r => r.UserId == userId || r.DeliverySignerId == userId || r.ClientUserId == userId)
            || await _context.MaintenanceTransferRequests.AnyAsync(t =>
                t.RequestedById == userId || t.SuggestedUserId == userId || t.DecidedById == userId || t.NewUserId == userId)
            || await _context.MaintenanceRequestActivities.AnyAsync(a => a.UserId == userId);

        public async Task<bool> ExistsForDepartmentAsync(int departmentId) =>
            await _context.MaintenanceRequests.AnyAsync(r => r.DepartmentId == departmentId);
    }
}
