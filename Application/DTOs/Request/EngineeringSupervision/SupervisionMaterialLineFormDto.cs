namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionMaterialLineFormDto
    {
        public string? MaterialCode { get; set; }
        public string Material { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        /// <summary>المسحوبة من المستودع، والمنفذة، والمعادة إليه</summary>
        public decimal WithdrawnQuantity { get; set; }
        public decimal ExecutedQuantity { get; set; }
        public decimal ReturnedQuantity { get; set; }
        public decimal? UnitPrice { get; set; }
        /// <summary>الإجراء المقترح في الفرق</summary>
        public string? ProposedAction { get; set; }
    }
}
