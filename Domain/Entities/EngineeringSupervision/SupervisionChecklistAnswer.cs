namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>«متوفر» أو «غير متوفر» لبند، على عرض أو على عقد: واحد منهما بالضبط (قيد CHECK)</summary>
    public class SupervisionChecklistAnswer
    {
        public int Id { get; set; }

        public int ItemId { get; set; }
        public SupervisionChecklistItem Item { get; set; } = null!;

        public int? BidId { get; set; }
        public SupervisionBid? Bid { get; set; }
        public int? ContractId { get; set; }
        public SupervisionContract? Contract { get; set; }

        public bool IsAvailable { get; set; }
        public string? Note { get; set; }
    }
}
