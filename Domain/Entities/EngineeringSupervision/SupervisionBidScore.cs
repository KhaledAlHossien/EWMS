namespace Domain.Entities.EngineeringSupervision
{
    public class SupervisionBidScore
    {
        public int BidId { get; set; }
        public SupervisionBid Bid { get; set; } = null!;

        public int CriterionId { get; set; }
        public SupervisionTenderCriterion Criterion { get; set; } = null!;

        public decimal Score { get; set; }
        public string? Note { get; set; }
    }
}
