using Domain.Entities.MapLayers;

namespace Application.Interfaces.MapLayers
{
    /// <summary>ملفات حقول «ملفات»: تُرفع معلّقة ثم تُربط بالسجل عند حفظه</summary>
    public interface IMapEntryFileService
    {
        /// <summary>data = المحتوى في القاعدة، أو null إن حُفظ في مجلد المرفقات (file.StorageKey)</summary>
        Task AddPendingAsync(MapEntryFile file, byte[]? data);
        /// <summary>متتبَّعة، بلا المحتوى</summary>
        Task<List<MapEntryFile>> GetByIdsAsync(IReadOnlyCollection<int> ids);
        /// <summary>مع السجل (لفحص الحد) ومن رفعه، بلا المحتوى</summary>
        Task<MapEntryFile?> GetByIdAsync(int id);
        Task<byte[]?> GetDataAsync(int id);
        Task DeleteAsync(MapEntryFile file);
        /// <summary>حذف الملفات المعلّقة (لم تُربط بسجل) المرفوعة قبل الوقت المحدد</summary>
        Task<int> DeletePendingBeforeAsync(DateTime cutoffUtc);
    }
}
