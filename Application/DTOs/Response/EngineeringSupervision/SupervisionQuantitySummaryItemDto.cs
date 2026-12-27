namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionQuantitySummaryItemDto
    {
        public int ContractItemId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal ContractQuantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal ExecutedQuantity { get; set; }
        /// <summary>الباقي من كمية العقد (0 بعد بلوغها)، وما زاد عليها</summary>
        public decimal RemainingQuantity { get; set; }
        public decimal OverrunQuantity { get; set; }
        /// <summary>نسبة المنفَّذ إلى كمية العقد (قد تتجاوز 100)</summary>
        public decimal ExecutedPercent { get; set; }
        public decimal ExecutedValue { get; set; }
    }
}
