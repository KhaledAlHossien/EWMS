using Domain.Entities.MapLayers;

namespace Application.Interfaces.MapLayers
{
    public interface IMapLayerService
    {
        /// <summary>طبقات فرع (null = كل الفروع) مع حقولها مرتبة وعدد سجلاتها</summary>
        Task<List<LayerWithCount>> GetAllAsync(int? branchId, bool includeInactive);
        /// <summary>متتبَّعة، مع الحقول والفرع</summary>
        Task<MapLayer?> GetByIdAsync(int id);
        Task<MapLayerField?> GetFieldAsync(int fieldId);
        Task<bool> NameExistsAsync(int branchId, string name, int? excludeId);

        Task AddAsync(MapLayer layer);
        /// <summary>rowVersion كما وصل: تعديل متزامن → رسالة</summary>
        Task UpdateAsync(MapLayer layer, byte[]? rowVersion);
        Task DeleteAsync(MapLayer layer);
        Task SaveChangesAsync();

        /// <summary>عدد السجلات التي لها قيمة في هذا الحقل</summary>
        Task<int> FieldUsageAsync(MapLayerField field);
        /// <summary>حذف نهائي: يُزال الحقل وقيمه من كل سجلات طبقته في معاملة واحدة</summary>
        Task PurgeFieldAsync(MapLayerField field);

        Task<bool> ExistsForBranchAsync(int branchId);
        Task<bool> ExistsForUserAsync(int userId);
    }
}
