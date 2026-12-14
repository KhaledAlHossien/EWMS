using Domain.Entities.Identity;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// مرفق في فرع الدراسات — جدول واحد لكل المرفقات، مالك واحد فقط (قيد CHECK على أعمدة المالك الثمانية).
    /// المحتوى في مجلد المرفقات على الخادم **دائماً** (StorageKey)، أيّاً كان FileStorage:Mode — ملفات المخططات قد تبلغ جيجابايت،
    /// فلا تُحفظ في القاعدة ولا سقف لحجمها (قرار المستخدم 2026-11-05).
    /// </summary>
    public class StudyAttachment
    {
        public int Id { get; set; }

        public int? RequestId { get; set; }
        public StudyRequest? Request { get; set; }
        public int? AssignmentId { get; set; }
        public StudyAssignment? Assignment { get; set; }
        public int? ResponseId { get; set; }
        public StudyAssignmentResponse? Response { get; set; }
        public int? StartOrderId { get; set; }
        public StudyStartOrder? StartOrder { get; set; }
        public int? ProjectId { get; set; }
        public StudyProject? Project { get; set; }
        public int? DrawingId { get; set; }
        public ProjectDrawing? Drawing { get; set; }
        public int? VersionId { get; set; }
        public ArchitecturalVersion? Version { get; set; }
        public int? DiwanTransactionId { get; set; }
        public StudyDiwanTransaction? DiwanTransaction { get; set; }

        public int AttachmentTypeId { get; set; }
        public StudyAttachmentType AttachmentType { get; set; } = null!;

        public int UploadedByUserId { get; set; }
        public User UploadedBy { get; set; } = null!;

        public string FileName { get; set; } = string.Empty;
        /// <summary>يُكشف من محتوى الملف لا من امتداده</summary>
        public string ContentType { get; set; } = string.Empty;
        /// <summary>بالبايت (long: بلا سقف 2GB)</summary>
        public long Size { get; set; }
        /// <summary>مفتاح الملف في مجلد المرفقات (studies/yyyy/MM/…)</summary>
        public string StorageKey { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }
}
