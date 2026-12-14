using Microsoft.AspNetCore.Mvc;

namespace API.Filters
{
    /// <summary>
    /// حد حجم طلب رفع ملفات حقول الطبقات من إعدادات الخادم (MapLayers:MaxFileMegabytes) بدل رقم ثابت:
    /// يُضبط قبل قراءة النموذج، ويُرفض الطلب الأكبر منه مباشرة برسالة عربية (413).
    /// </summary>
    public class MapFileUploadLimitAttribute : TypeFilterAttribute
    {
        public MapFileUploadLimitAttribute() : base(typeof(MapFileUploadLimitFilter)) { }
    }
}
