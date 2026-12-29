namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>المغلف المالي لعرض</summary>
    public class SupervisionBidPriceFormDto
    {
        /// <summary>السعر الإجمالي المكتوب في العرض؛ فارغ مع أسعار البنود = مجموعها</summary>
        public decimal? Price { get; set; }
        /// <summary>مدة التنفيذ التي يعرضها بالأيام</summary>
        public int? DurationDays { get; set; }
        public string? OfferNotes { get; set; }
        /// <summary>السعر الإفرادي لكل بند مطروح: كلها أو لا شيء؛ null = بلا تغيير</summary>
        public List<SupervisionBidPriceItemFormDto>? Items { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
