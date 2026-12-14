namespace Application.Common
{
    /// <summary>
    /// أرشيف ZIP يُبنى أثناء الإرسال (2026-12-10): قائمة الملفات فقط، والمحتوى يُقرأ من المجلد ملفاً ملفاً عند الكتابة —
    /// لا شيء في الذاكرة ولا ملف مؤقت مهما كبر المجموع. ReadmeLines تُكتب في «اقرأني.txt» آخر الأرشيف مع الملفات المفقودة.
    /// </summary>
    public sealed class ZipDownload
    {
        public string FileName { get; init; } = "download.zip";
        public List<ZipDownloadEntry> Entries { get; init; } = [];
        public List<string> ReadmeLines { get; init; } = [];
        public long TotalSize => Entries.Sum(e => e.Size);
    }
}
