using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// محضر جلسة فض (وثائق أو فنية أو مالية) بإقرارات لجنته وتوصيتها. أعضاء قرار لجنته هم من يوقّعه، ومعهم من أُضيف إلى الجلسة
    /// «عضواً متمماً» (أعضاء الوثيقة نفسها). أرشفته تنقل العملية إلى خطوتها التالية.
    /// </summary>
    public class SupervisionTenderSession
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        public SupervisionTenderPhase Phase { get; set; }
        /// <summary>قرار تشكيل لجنة الفض: الفنية للوثائق والفني، والمالية للمالي</summary>
        public int CommitteeDocumentId { get; set; }
        public SupervisionDocument CommitteeDocument { get; set; } = null!;

        public DateTime HeldAt { get; set; }
        public string? Place { get; set; }
        /// <summary>المراقب من خارج اللجنة</summary>
        public string? ObserverName { get; set; }

        // إقرارات اللجنة: ما لم يُقرّ به يُشرح في ملخص المحضر
        /// <summary>عدد المغلفات مطابق لسجل الاستلام</summary>
        public bool CountMatches { get; set; }
        /// <summary>لا محروم من التعاقد بين العارضين</summary>
        public bool NoBanned { get; set; }
        /// <summary>لا قرابة بين أعضاء اللجنة والعارضين</summary>
        public bool NoKinship { get; set; }

        /// <summary>للمالية: العرض الموصى بالترسية عليه؛ فارغ = توصي بإعلان الفشل</summary>
        public int? RecommendedBidId { get; set; }
        public SupervisionBid? RecommendedBid { get; set; }
        /// <summary>للمالية: بالإجماع (true) أو بالأغلبية</summary>
        public bool? IsUnanimous { get; set; }
        // إقرارا المالية؛ null = لم تُسأل اللجنة (المحاضر الأقدم)، فلا يُنسب إليها إقرار ولا امتناع
        /// <summary>للمالية: فُضّت العروض بالتسلسل المدوّن في محضر التسجيل، وأشّر رئيس اللجنة على المفتوح منها</summary>
        public bool? OpenedInOrder { get; set; }
        /// <summary>للمالية: تحققت اللجنة من النتائج الحسابية للعروض</summary>
        public bool? PricesVerified { get; set; }

        /// <summary>جدول نتائجها كما اعتُمد (يُكتب عند أرشفتها ويُمحى بعودتها مسودة)</summary>
        public List<SupervisionTenderSessionResult> Results { get; set; } = [];
    }
}
