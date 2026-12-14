using Domain.Enums.MapLayers;

namespace Domain.Entities.MapLayers
{
    /// <summary>حقل في طبقة. الحذف مع وجود قيم يُخيَّر فيه المستخدم: إخفاء (تبقى القيم) أو حذف نهائي مع قيمه</summary>
    public class MapLayerField
    {
        public int Id { get; set; }
        public int LayerId { get; set; }
        public MapLayer Layer { get; set; } = null!;

        public string Label { get; set; } = string.Empty;
        public MapFieldType Type { get; set; } = MapFieldType.Text;
        public bool IsRequired { get; set; }
        /// <summary>خيارات القائمة (Select) — مصفوفة JSON من النصوص</summary>
        public string Options { get; set; } = "[]";
        public int SortOrder { get; set; }
        /// <summary>مخفي: لا يظهر في النماذج والعرض، وقيمه محفوظة ويمكن إعادته</summary>
        public bool IsHidden { get; set; }

        // ───── حقل الملفات (Files) فقط؛ 0 و"[]" لغيره ─────
        /// <summary>أقصى عدد ملفات في الحقل للسجل الواحد</summary>
        public int MaxFiles { get; set; }
        /// <summary>أقصى حجم للملف الواحد بالـ MB (لا يتجاوز سقف النظام MapLayers:MaxFileMegabytes)</summary>
        public int MaxFileMegabytes { get; set; }
        /// <summary>مجموعات الصيغ المسموحة — مصفوفة JSON من مفاتيح MapFileRules (images, pdf, office…)</summary>
        public string FileKinds { get; set; } = "[]";
    }
}
