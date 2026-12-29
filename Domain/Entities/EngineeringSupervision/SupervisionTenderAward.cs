namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// كتاب اعتماد الترسية على محضر الجلسة المالية: الفائز واحتياطه، والقيمة والمدة اللتان يُكتب بهما العقد (قد تنزل القيمة عن
    /// العرض بالتفاوض). أرشفته ترسي العملية.
    /// </summary>
    public class SupervisionTenderAward
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>محضر الجلسة المالية الذي يعتمده، ولجنته توقّع الكتاب أيضاً</summary>
        public int SessionDocumentId { get; set; }
        public SupervisionTenderSession Session { get; set; } = null!;

        public int BidId { get; set; }
        public SupervisionBid Bid { get; set; } = null!;
        public int? ReserveBidId { get; set; }
        public SupervisionBid? ReserveBid { get; set; }

        public decimal Value { get; set; }
        public int DurationDays { get; set; }
    }
}
