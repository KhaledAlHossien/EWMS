using Domain.Entities.Identity;

namespace Domain.Entities.MapLayers
{
    /// <summary>
    /// ملف في حقل «ملفات» لسجل طبقة. يُرفع أولاً «معلّقاً» (EntryId = null) ثم يُربط بالسجل عند حفظه؛
    /// المعلّق الذي لا يُربط تحذفه خدمة الخلفية بعد 24 ساعة. المحتوى في جدول منفصل كي لا تحمّله القوائم.
    /// </summary>
    public class MapEntryFile
    {
        public int Id { get; set; }
        /// <summary>null = معلّق (رُفع ولم يُحفظ السجل بعد)</summary>
        public int? EntryId { get; set; }
        public MapEntry? Entry { get; set; }
        public int FieldId { get; set; }
        public MapLayerField Field { get; set; } = null!;

        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        /// <summary>مجموعة الصيغة (images, pdf, office…) كما كشفها الخادم من محتوى الملف</summary>
        public string Kind { get; set; } = string.Empty;
        public long Size { get; set; }

        public int UploadedByUserId { get; set; }
        public User UploadedByUser { get; set; } = null!;
        public DateTime UploadedAt { get; set; }

        /// <summary>مفتاح المحتوى في مجلد المرفقات (FileStorage:Mode=FileSystem)؛ null = المحتوى في جدول المحتوى بالقاعدة</summary>
        public string? StorageKey { get; set; }
        public MapEntryFileContent? Content { get; set; }
    }
}
