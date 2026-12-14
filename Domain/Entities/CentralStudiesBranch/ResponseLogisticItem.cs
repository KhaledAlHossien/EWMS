namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>مورد لوجستي مقترح (سيارة، جهاز، معدات…)</summary>
    public class ResponseLogisticItem
    {
        public int Id { get; set; }
        public int ResponseId { get; set; }
        public string Item { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string? Note { get; set; }
    }
}
