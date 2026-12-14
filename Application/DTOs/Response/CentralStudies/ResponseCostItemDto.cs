namespace Application.DTOs.Response.CentralStudies
{
    public class ResponseCostItemDto
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public int Repetitions { get; set; }
        /// <summary>الكلفة كاملة = الكمية × سعر الوحدة × التكرار</summary>
        public decimal Total { get; set; }
    }
}
