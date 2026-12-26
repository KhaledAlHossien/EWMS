namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionBoqItemFormDto
    {
        public string? Code { get; set; }
        /// <summary>الباب أو الاختصاص</summary>
        public string? Section { get; set; }
        public string? Description { get; set; }
        public string? Unit { get; set; }
        public decimal Quantity { get; set; }
        public decimal? EstimatedUnitPrice { get; set; }
    }
}
