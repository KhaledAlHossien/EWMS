namespace Application.DTOs.Response.MapLayers
{
    public class MapLayerFieldDto
    {
        public int Id { get; set; }
        public string Label { get; set; } = string.Empty;
        public int Type { get; set; }
        public bool IsRequired { get; set; }
        public List<string> Options { get; set; } = [];
        public int SortOrder { get; set; }
        /// <summary>مخفي: لا يظهر في النماذج، وقيمه محفوظة (يُعاد من صفحة الطبقات)</summary>
        public bool IsHidden { get; set; }
        /// <summary>حقل الملفات (7): أقصى عدد ملفات، وأقصى حجم للملف بالـ MB، ومجموعات الصيغ</summary>
        public int MaxFiles { get; set; }
        public int MaxFileMegabytes { get; set; }
        public List<string> FileKinds { get; set; } = [];
    }
}
