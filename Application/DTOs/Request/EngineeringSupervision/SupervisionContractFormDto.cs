namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>
    /// عقد قيد الإعداد. القيمة فارغة = مجموع البنود. الشروط فارغة = إعدادات الفرع عند الإنشاء، وتبقى كما هي عند التعديل.
    /// </summary>
    public class SupervisionContractFormDto
    {
        /// <summary>عند الإنشاء فقط</summary>
        public int ProjectId { get; set; }
        public int ContractorId { get; set; }
        /// <summary>رقم العقد الرسمي — يلزم عند تسجيل التوقيع لا قبله</summary>
        public string? Number { get; set; }
        /// <summary>موضوع العقد</summary>
        public string Title { get; set; } = string.Empty;
        public string? Scope { get; set; }
        /// <summary>1 دولار، 2 ليرة سورية</summary>
        public int Currency { get; set; }
        public decimal? UsdToSypRate { get; set; }
        public decimal? Value { get; set; }
        public int DurationDays { get; set; }
        public SupervisionTermsDto? Terms { get; set; }
        public string? PaymentTerms { get; set; }
        /// <summary>اختيارية: يُقبل عقد بقيمة إجمالية فقط</summary>
        public List<SupervisionContractItemFormDto> Items { get; set; } = [];
        public byte[]? RowVersion { get; set; }
    }
}
