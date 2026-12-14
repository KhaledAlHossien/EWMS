namespace Application.Interfaces.CentralStudies
{
    /// <summary>ملف مخطط (DrawingId) أو نسخة معمارية (VersionId) كما يحتاجه أرشيف ZIP</summary>
    public sealed record StudyDrawingFileRow(int Id, int? DrawingId, int? VersionId, string FileName, string StorageKey, long Size, DateTime UploadedAt);
}
