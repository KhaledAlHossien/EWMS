namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionPriceMatchLineDto
    {
        /// <summary>0 = بند صارت له كمية معتمدة بعد آخر حفظ للمسودة</summary>
        public int Id { get; set; }
        public int ContractItemId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal StatementsQuantity { get; set; }
        /// <summary>المعتمدة ميدانياً حتى تقرير الكميات المعتمد</summary>
        public decimal ApprovedQuantity { get; set; }
        /// <summary>المعتمدة − الكشوف (السالب يُحسم من المقاول)</summary>
        public decimal Difference { get; set; }
        public decimal UnitPrice { get; set; }
        /// <summary>قيمة الفرق بسعر العقد</summary>
        public decimal DifferenceValue { get; set; }
        public string? Note { get; set; }
    }
}
