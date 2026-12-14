namespace Application.DTOs.Request.MapLayers
{
    /// <summary>حقل في نموذج الطبقة: Id = حقل موجود يُعدَّل، وبدونه حقل جديد. الترتيب = ترتيب القائمة</summary>
    public class MapLayerFieldRequestDto
    {
        public int? Id { get; set; }
        public string Label { get; set; } = string.Empty;
        /// <summary>1 نص، 2 نص طويل، 3 رقم، 4 تاريخ، 5 قائمة اختيار، 6 نعم/لا، 7 ملفات</summary>
        public int Type { get; set; } = 1;
        public bool IsRequired { get; set; }
        /// <summary>خيارات القائمة (للنوع 5 فقط)</summary>
        public List<string> Options { get; set; } = [];
        /// <summary>حقل الملفات (7): أقصى عدد ملفات (1–20)</summary>
        public int MaxFiles { get; set; }
        /// <summary>حقل الملفات (7): أقصى حجم للملف بالـ MB (لا يتجاوز سقف النظام)</summary>
        public int MaxFileMegabytes { get; set; }
        /// <summary>حقل الملفات (7): مجموعات الصيغ المسموحة (images, pdf, office, text, cad, maps, archives, media)</summary>
        public List<string> FileKinds { get; set; } = [];
    }
}
