namespace Application.Interfaces.MapLayers
{
    /// <summary>إعدادات طبقات الخرائط من إعدادات الخادم</summary>
    public interface IMapLayerSettings
    {
        /// <summary>سقف حجم الملف الواحد بالـ MB لكل حقول الملفات (MapLayers:MaxFileMegabytes، الافتراضي 100)</summary>
        int MaxFileMegabytes { get; }
    }
}
