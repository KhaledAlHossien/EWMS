namespace Application.DTOs.Response.MapLayers
{
    /// <summary>إعدادات رفع الملفات: سقف النظام ومجموعات الصيغ (لمنشئ الحقول ونموذج السجل)</summary>
    public class MapFileOptionsDto
    {
        public int MaxFileMegabytes { get; set; }
        public int MaxFilesPerField { get; set; }
        public List<MapFileKindDto> Kinds { get; set; } = [];
    }
}
