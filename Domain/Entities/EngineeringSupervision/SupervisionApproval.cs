using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// اسم على الوثيقة أو توقيع إلكتروني عليها. الاسم على الورق: من خرج إلى الزيارة أو وقّع الورقة، موظف أو اسم كما كُتب.
    /// والتوقيع الإلكتروني بالمنصب (يوقّعه من يملك صلاحيته) أو بعضوية اللجنة (العضو نفسه)، ويُنشأ عند إرسال الوثيقة للتوقيع
    /// (قيد CHECK لكل نوع).
    /// </summary>
    public class SupervisionApproval
    {
        public int Id { get; set; }

        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        public SupervisionApprovalKind Kind { get; set; } = SupervisionApprovalKind.PaperName;
        /// <summary>ترتيب الاسم على الورقة؛ وللتوقيع الإلكتروني رقم خطوته: توقيعات الخطوة الواحدة بأي ترتيب، والتالية تنتظرها</summary>
        public int SortOrder { get; set; }

        /// <summary>الموظف على الورق، أو عضو اللجنة، أو من وقّع بالمنصب (فارغ حتى يوقّع)</summary>
        public int? UserId { get; set; }
        public User? User { get; set; }
        public string? PersonName { get; set; }
        /// <summary>الصفة: ممثل الجهة المالكة، المقاول، رئيس اللجنة… وللتوقيع بالمنصب المسمى الوظيفي وقت التوقيع</summary>
        public string? Title { get; set; }

        // التوقيع الإلكتروني وحده
        public SupervisionSignerRole? Role { get; set; }
        public SupervisionApprovalDecision? Decision { get; set; }
        public DateTime? DecidedAt { get; set; }
        /// <summary>نسخة توقيعه المعمول بها وقت القرار (فارغة إن لم يرفع توقيعاً)</summary>
        public int? SignatureId { get; set; }
        public UserSignature? Signature { get; set; }
        /// <summary>ملاحظته أو سبب رفضه؛ وفي المخالصة ملاحظات القسم</summary>
        public string? Note { get; set; }
        /// <summary>حسم القسم في مخالصة الاستلام المؤقت، بعملة العقد</summary>
        public decimal? DeductionAmount { get; set; }
    }
}
