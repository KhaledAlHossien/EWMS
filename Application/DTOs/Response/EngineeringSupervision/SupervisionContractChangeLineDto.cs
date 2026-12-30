namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionContractChangeLineDto
    {
        /// <summary>فارغ لبند جديد حتى يُعتمد الأمر، فيصير بنداً في العقد</summary>
        public int? ContractItemId { get; set; }
        public int? BoqItemId { get; set; }
        /// <summary>بند جديد أضافه هذا الأمر</summary>
        public bool IsNew { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal QuantityBefore { get; set; }
        public decimal QuantityChange { get; set; }
        public decimal QuantityAfter { get; set; }
        public decimal UnitPrice { get; set; }
        /// <summary>أثر البند على قيمة العقد (±)</summary>
        public decimal ValueChange { get; set; }
        /// <summary>تعليل سعر البند الجديد</summary>
        public string? PriceReason { get; set; }
        /// <summary>سعره التقديري في جدول الكميات وعملته، لمن يرى الأسعار التقديرية</summary>
        public decimal? EstimatedUnitPrice { get; set; }
        public string? EstimatedCurrencyName { get; set; }
    }
}
