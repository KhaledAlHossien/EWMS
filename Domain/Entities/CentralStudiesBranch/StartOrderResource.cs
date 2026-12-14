namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>مورد مخصص للدراسة</summary>
    public class StartOrderResource
    {
        public int Id { get; set; }
        public int StartOrderId { get; set; }
        public string Item { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string? Note { get; set; }
    }
}
