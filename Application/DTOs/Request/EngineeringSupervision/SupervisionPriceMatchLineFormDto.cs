namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>كمية بند من العقد في الكشوف المالية</summary>
    public class SupervisionPriceMatchLineFormDto
    {
        public int ContractItemId { get; set; }
        /// <summary>الكمية الإجمالية في الكشوف؛ null = صفر</summary>
        public decimal? StatementsQuantity { get; set; }
        public string? Note { get; set; }
    }
}
