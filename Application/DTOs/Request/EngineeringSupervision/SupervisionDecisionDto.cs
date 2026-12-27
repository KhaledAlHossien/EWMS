namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>قرار على توقيع إلكتروني</summary>
    public class SupervisionDecisionDto
    {
        /// <summary>2 موافق، 3 موافق بملاحظات، 4 مرفوض (يعيد الوثيقة إلى من أعدّها)</summary>
        public int Decision { get; set; }
        /// <summary>إلزامية للنوعين 3 و4</summary>
        public string? Note { get; set; }
        /// <summary>حسم القسم، لمخالصات محضر الاستلام المؤقت وحدها، بعملة العقد</summary>
        public decimal? DeductionAmount { get; set; }
    }
}
