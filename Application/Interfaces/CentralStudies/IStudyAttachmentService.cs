using Domain.Entities.CentralStudiesBranch;

namespace Application.Interfaces
{
    public interface IStudyAttachmentService
    {
        /// <summary>مرفقات مالك واحد مع النوع ومن رفعها (بلا المحتوى)</summary>
        Task<List<StudyAttachment>> GetForOwnerAsync(StudyEntityType ownerType, int ownerId);
        /// <summary>
        /// مرفقات عدة مخططات ونسخ معمارية دفعة واحدة (صفحة الطباعة والأرشفة) كـ DTO جاهز: إسقاط مسطّح باسم النوع ومن رفع فقط،
        /// بلا تحميل المستخدمين. OwnerType/OwnerId = المخطط (8) أو النسخة (9)، وCanDelete = false (الصفحة للعرض فقط).
        /// </summary>
        Task<List<Application.DTOs.Response.StudyAttachmentDto>> GetForDrawingsAsync(IReadOnlyCollection<int> drawingIds, IReadOnlyCollection<int> versionIds);
        /// <summary>
        /// ملفات عدة مخططات ونسخ معمارية للتنزيل المضغوط: المفتاح والاسم والحجم فقط، بإسقاط مسطّح بلا ترتيب في SQL.
        /// </summary>
        Task<List<StudyDrawingFileRow>> GetFilesForDrawingsAsync(IReadOnlyCollection<int> drawingIds, IReadOnlyCollection<int> versionIds);
        Task<StudyAttachment?> GetByIdAsync(int id);
        Task<int> CountForOwnerAsync(StudyEntityType ownerType, int ownerId);
        /// <summary>مرفقات المالك المرفوعة بعد لحظة معيّنة (صورة كتاب الجولة الجديدة في معاملة الديوان)</summary>
        Task<int> CountForOwnerSinceAsync(StudyEntityType ownerType, int ownerId, DateTime since);
        /// <summary>السجل فقط — الملف نفسه في مجلد المرفقات (StorageKey)</summary>
        Task AddAsync(StudyAttachment attachment);
        Task DeleteAsync(StudyAttachment attachment);
    }

    /// <summary>ملف مخطط (DrawingId) أو نسخة معمارية (VersionId) كما يحتاجه أرشيف ZIP</summary>
    public sealed record StudyDrawingFileRow(int Id, int? DrawingId, int? VersionId, string FileName, string StorageKey, long Size, DateTime UploadedAt);
}
