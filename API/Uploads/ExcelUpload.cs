namespace API.Uploads
{
    /// <summary>ملف Excel مرفوع في حقل file: يُفحص حجمه ويُقرأ إلى الذاكرة (استيراد البنود والكميات والمواد)</summary>
    public static class ExcelUpload
    {
        public const long MaxFileBytes = 5 * 1024 * 1024;
        /// <summary>حدّ الطلب كاملاً: الملف وأغلفة multipart</summary>
        public const long MaxRequestBytes = MaxFileBytes + 1024 * 1024;

        public static async Task<MemoryStream> ReadAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) throw new InvalidOperationException("اختر ملف Excel");
            if (file.Length > MaxFileBytes) throw new InvalidOperationException("حجم الملف يتجاوز 5MB");
            var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;
            return stream;
        }
    }
}
