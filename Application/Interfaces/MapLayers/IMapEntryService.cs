using Domain.Entities.MapLayers;

namespace Application.Interfaces.MapLayers
{
    public interface IMapEntryService
    {
        /// <summary>مع الطبقة (وحقولها) والموقع والقسم والفرع ومن أنشأ/عدّل</summary>
        Task<MapEntry?> GetByIdAsync(int id);
        /// <summary>سجلات موقع ضمن حدّ المستخدم</summary>
        Task<List<MapEntry>> GetForSiteAsync(int siteId, EntryScope scope);
        Task<bool> ExistsAsync(int layerId, int siteId, int? excludeId);
        Task<int> CountForLayerAsync(int layerId);

        /// <summary>يحفظ السجل ويربط ملفاته المعلّقة ويحذف المزالة منها في حفظ واحد</summary>
        Task AddAsync(MapEntry entry, MapEntryFileChanges files);
        Task UpdateAsync(MapEntry entry, byte[]? rowVersion, MapEntryFileChanges files);
        Task DeleteAsync(MapEntry entry);

        Task<bool> ExistsForSiteAsync(int siteId);
        Task<bool> ExistsForDepartmentAsync(int departmentId);
        Task<bool> ExistsForBranchAsync(int branchId);
        Task<bool> ExistsForUserAsync(int userId);
    }
}
