namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>السعر الإفرادي لبند في العرض، بعملة العملية؛ ومنه تُملأ أسعار بنود العقد عند الترسية</summary>
    public class SupervisionBidPrice
    {
        public int BidId { get; set; }
        public SupervisionBid Bid { get; set; } = null!;

        public int BoqItemId { get; set; }
        public SupervisionBoqItem BoqItem { get; set; } = null!;

        public decimal UnitPrice { get; set; }
    }
}
