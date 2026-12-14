using Application.DTOs.Request.DeviceInventory;
using Domain.Entities.DeviceInventory;

namespace Application.Interfaces.DeviceInventory
{
    public interface IDeviceSiteService
    {
        /// <summary>مع الجهاز والموقع والقسم والفرع</summary>
        Task<DeviceSite?> GetByIdAsync(int id);
        Task<InstallationRow?> GetRowAsync(int id);

        /// <summary>بحث مقسّم صفحات ضمن حدّ المستخدم (مرتّب بالموقع ثم الجهاز ثم الـ IP)</summary>
        Task<(List<InstallationRow> Items, int TotalCount)> SearchAsync(InstallationFilterDto filter, InstallationScope scope, int page, int pageSize);
        /// <summary>كل نتائج البحث بلا تقسيم (للتصدير) — حد أقصى للحماية</summary>
        Task<List<InstallationRow>> ExportAsync(InstallationFilterDto filter, InstallationScope scope, int max);

        /// <summary>تركيبات أخرى بنفس الـ IP في الموقع (ضمن حدّ المستخدم)</summary>
        Task<List<DeviceSite>> IpInUseAsync(int siteId, string ip, int? excludeId, InstallationScope scope);

        /// <summary>حراسة حذف الفرع والقسم (المفتاحان Restrict)</summary>
        Task<bool> ExistsForBranchAsync(int branchId);
        Task<bool> ExistsForDepartmentAsync(int departmentId);

        Task<DeviceSite> AddAsync(DeviceSite deviceSite);
        Task UpdateAsync(DeviceSite deviceSite, byte[]? rowVersion);
        Task DeleteAsync(DeviceSite deviceSite);
        /// <summary>استيراد: الأجهزة الجديدة ثم التركيبات في معاملة واحدة</summary>
        Task ImportAsync(List<Device> newDevices, List<DeviceSite> installations);
    }
}
