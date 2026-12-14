namespace Application.DTOs.Response.MapLayers
{
    public class MapEntryFileDto
    {
        public int Id { get; set; }
        public int FieldId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        /// <summary>مجموعة الصيغة كما كشفها الخادم (images, pdf, office…)</summary>
        public string Kind { get; set; } = string.Empty;
        public long Size { get; set; }
        /// <summary>صورة أو PDF تُعاين داخل الصفحة؛ غيرها يُنزَّل</summary>
        public bool Previewable { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }
}
