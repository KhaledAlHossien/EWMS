using Domain.Entities.Identity;

namespace Domain.Entities.AssignedTasks
{
    /// <summary>
    /// مرفق مهمة (قرار المستخدم 2026-10-07): PDF أو صورة JPG/PNG أو مستند Office، حتى 10 ملفات × 10MB لكل مهمة، يُرفق في أي وقت قبل «تم التنفيذ».
    /// البيانات الوصفية هنا، والمحتوى في AssignedTaskAttachmentContent (جدول مستقل) كي لا يُحمَّل الملف مع لوحة المهام.
    /// </summary>
    public class AssignedTaskAttachment
    {
        public int Id { get; set; }
        public int AssignedTaskId { get; set; }
        public AssignedTask AssignedTask { get; set; } = null!;

        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;   // يُحدَّد من محتوى الملف لا من المتصفح
        public int Size { get; set; }

        public int UploadedByUserId { get; set; }
        public User UploadedByUser { get; set; } = null!;
        public DateTime UploadedAt { get; set; }

        /// <summary>مفتاح المحتوى في مجلد المرفقات (FileStorage:Mode=FileSystem)؛ null = المحتوى في جدول المحتوى بالقاعدة</summary>
        public string? StorageKey { get; set; }
        public AssignedTaskAttachmentContent? Content { get; set; }
    }
}
