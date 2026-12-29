using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// مرفق في الإشراف: جدول واحد بمالك واحد (قيد CHECK). المحتوى في مجلد المرفقات دائماً كمرفقات الدراسات
    /// (supervision/projects/{id} أو contractors/{id}، وbranches/{id} لقراري لجنتي الفض)، بلا سقف حجم.
    /// </summary>
    public class SupervisionAttachment
    {
        public int Id { get; set; }

        public int? ProjectId { get; set; }
        public SupervisionProject? Project { get; set; }
        public int? ContractId { get; set; }
        public SupervisionContract? Contract { get; set; }
        public int? ContractorId { get; set; }
        public SupervisionContractor? Contractor { get; set; }
        public int? GuaranteeId { get; set; }
        public SupervisionGuarantee? Guarantee { get; set; }
        /// <summary>وثيقة أو زيارة أو محضر حصر أو مطابقة مواد</summary>
        public int? DocumentId { get; set; }
        public SupervisionDocument? Document { get; set; }
        public int? TenderId { get; set; }
        public SupervisionTender? Tender { get; set; }
        /// <summary>مغلفات العرض بعد فتحها</summary>
        public int? BidId { get; set; }
        public SupervisionBid? Bid { get; set; }

        /// <summary>الملاحظة التي توثّقها صورة في زيارة (المخالفة أو معالجتها) — ليست مالكاً للمرفق</summary>
        public int? FindingId { get; set; }
        public SupervisionFinding? Finding { get; set; }

        public SupervisionAttachmentKind Kind { get; set; }
        /// <summary>شرح الملف أو الصورة</summary>
        public string? Caption { get; set; }

        public string FileName { get; set; } = string.Empty;
        /// <summary>يُكشف من محتوى الملف لا من امتداده</summary>
        public string ContentType { get; set; } = string.Empty;
        /// <summary>بالبايت</summary>
        public long Size { get; set; }
        /// <summary>مفتاح الملف في مجلد المرفقات</summary>
        public string StorageKey { get; set; } = string.Empty;

        public int UploadedByUserId { get; set; }
        public User UploadedBy { get; set; } = null!;
        public DateTime UploadedAt { get; set; }
    }
}
