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
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total { get; set; }
        /// <summary>كمية البند في الجدول، وما تعاقدت عليه منه عقود أخرى في المشروع</summary>
        public decimal? BoqQuantity { get; set; }
        public decimal? OtherContractsQuantity { get; set; }
    }
}
