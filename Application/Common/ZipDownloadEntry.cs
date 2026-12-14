namespace Application.Common
{
    /// <summary>ملف داخل أرشيف ZIP يُنزَّل: مساره في الأرشيف ومفتاحه في مجلد المرفقات</summary>
    public sealed record ZipDownloadEntry(string Path, string StorageKey, long Size, DateTime ModifiedAt);
}
