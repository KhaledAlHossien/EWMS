namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionContractItemDto
    {
        public int Id { get; set; }
        public int? BoqItemId { get; set; }
        /// <summary>نسخة جدول الكميات التي رُبط بها البند</summary>
        public int? BoqId { get; set; }
        public int? BoqVersion { get; set; }
        public int SortOrder { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        /// <summary>الأصلية (صفر لبند أضافه أمر تغيير)، وما زادته الأوامر المعتمدة أو أنقصته، والكمية الآن</summary>
        public decimal Quantity { get; set; }
        public decimal QuantityChange { get; set; }
        public decimal CurrentQuantity => Quantity + QuantityChange;
        public decimal UnitPrice { get; set; }
        /// <summary>الكمية الآن × السعر</summary>
        public decimal Total { get; set; }
        /// <summary>كمية البند في الجدول، وما تعاقدت عليه منه عقود أخرى في المشروع</summary>
        public decimal? BoqQuantity { get; set; }
        public decimal? OtherContractsQuantity { get; set; }
    }
}
