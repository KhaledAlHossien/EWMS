using Domain.Entities.DeviceInventory;
using Domain.Enums.DeviceInventory;

namespace Application.Interfaces.DeviceInventory
{
    public interface IDeviceInventoryLogService
    {
        Task AddAsync(DeviceInventoryLog log);
        Task AddRangeAsync(IEnumerable<DeviceInventoryLog> logs);
        Task<(List<DeviceInventoryLog> Items, int TotalCount)> GetAsync(DeviceInventoryEntity type, int entityId, int page, int pageSize);
        Task<bool> ExistsForUserAsync(int userId);
    }
}
