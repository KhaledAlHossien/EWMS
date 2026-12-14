using Application.Interfaces.DeviceInventory;
using Domain.Entities.DeviceInventory;
using Domain.Enums.DeviceInventory;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.DeviceInventory
{
    public class DeviceInventoryLogService : IDeviceInventoryLogService
    {
        private readonly DataContext _context;

        public DeviceInventoryLogService(DataContext context)
        {
            _context = context;
        }

        public async Task AddAsync(DeviceInventoryLog log)
        {
            _context.DeviceInventoryLogs.Add(log);
            await _context.SaveChangesAsync();
        }

        public async Task AddRangeAsync(IEnumerable<DeviceInventoryLog> logs)
        {
            _context.DeviceInventoryLogs.AddRange(logs);
            await _context.SaveChangesAsync();
        }

        public async Task<(List<DeviceInventoryLog> Items, int TotalCount)> GetAsync(DeviceInventoryEntity type, int entityId, int page, int pageSize)
        {
            var query = _context.DeviceInventoryLogs.AsNoTracking().Where(l => l.EntityType == type && l.EntityId == entityId);
            var total = await query.CountAsync();
            var items = await query.Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync();
            return (items, total);
        }

        public async Task<bool> ExistsForUserAsync(int userId) =>
            await _context.DeviceInventoryLogs.AnyAsync(l => l.UserId == userId);
    }
}
