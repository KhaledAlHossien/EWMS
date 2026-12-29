using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>معيار تقييم في عملية بعينها: يبدأ من بطاقة التحليل الفني ويُعدَّل في المسودة</summary>
    public class SupervisionTenderCriterion
    {
        public int Id { get; set; }

        public int TenderId { get; set; }
        public SupervisionTender Tender { get; set; } = null!;

        /// <summary>وثائق أو فني</summary>
        public SupervisionTenderPhase Phase { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal MaxScore { get; set; }
        /// <summary>شرط لازم: صفر فيه يستبعد العرض مهما كان مجموعه</summary>
        public bool IsMandatory { get; set; }
        public int SortOrder { get; set; }
    }
}
