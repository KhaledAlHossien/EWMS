namespace Application.DTOs.Response.Common
{
    /// <summary>
    /// رابط تنزيل قصير العمر (IDownloadTokenService): تفتحه الواجهة بالتنقل المباشر (لا HttpClient) فيُكتب الملف إلى القرص.
    /// Url نسبي يبدأ بـ /api، وصالح حتى ExpiresAt (UTC، دقيقتان) لهذا المستخدم وجلسته فقط.
    /// </summary>
    public class DownloadLinkDto
    {
        public string Url { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string FileName { get; set; } = string.Empty;
        public int FileCount { get; set; }
        /// <summary>مجموع أحجام الملفات بالبايت (الأرشيف بلا ضغط فهو بحجمها تقريباً)</summary>
        public long TotalSize { get; set; }
    }
}
