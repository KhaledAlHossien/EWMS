namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionContractItemFormDto
    {
        /// <summary>فارغ = بند جديد</summary>
        public int? Id { get; set; }
        /// <summary>أصله في جدول الكميات؛ معه يؤخذ الكود والوصف والوحدة من الجدول ويُتجاهل ما أُرسل منها</summary>
        public int? BoqItemId { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public string? Unit { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
