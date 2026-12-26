namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionBoqItemDto
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
        public string Code { get; set; } = string.Empty;
        public string? Section { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal? EstimatedUnitPrice { get; set; }
        public decimal? EstimatedTotal { get; set; }
        /// <summary>ما تعاقدت عليه عقود المشروع غير الملغاة ولا المفسوخة من هذا البند</summary>
        public decimal ContractedQuantity { get; set; }
    }
}
