namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionTenderItemDto
    {
        public int BoqItemId { get; set; }
        /// <summary>نسخة جدول الكميات التي هو منها</summary>
        public int BoqVersion { get; set; }
        public int SortOrder { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        /// <summary>المطروح</summary>
        public decimal Quantity { get; set; }
        /// <summary>كمية البند في جدول الكميات</summary>
        public decimal BoqQuantity { get; set; }
        /// <summary>لمن يملك رؤية الأسعار التقديرية وحده</summary>
        public decimal? EstimatedUnitPrice { get; set; }
    }
}
