namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>بند مطروح وسعره في العرض (null = بلا سعر)</summary>
    public class SupervisionBidPriceDto
    {
        public int BoqItemId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? Total { get; set; }
    }
}
