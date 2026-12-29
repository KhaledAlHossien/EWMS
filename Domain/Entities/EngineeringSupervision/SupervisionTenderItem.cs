namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>بند مطروح من جدول الكميات، كله أو جزء منه. عملية بلا بنود = عرض بسعر إجمالي</summary>
    public class SupervisionTenderItem
    {
        public int TenderId { get; set; }
        public SupervisionTender Tender { get; set; } = null!;

        public int BoqItemId { get; set; }
        public SupervisionBoqItem BoqItem { get; set; } = null!;

        public decimal Quantity { get; set; }
    }
}
