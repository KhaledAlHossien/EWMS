namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>
    /// ما بلغته أوامر التغيير من حدها في شروط العقد. الزيادة والنقص يُقارَن كلٌّ منهما وحده بالحد، فلا يخفي نقص كبير زيادة أكبر.
    /// النسب من قيمة العقد الأصلية.
    /// </summary>
    public class SupervisionChangeLimitDto
    {
        public decimal LimitPercent { get; set; }
        public decimal LimitValue { get; set; }
        public decimal Increases { get; set; }
        public decimal IncreasePercent { get; set; }
        public decimal Decreases { get; set; }
        public decimal DecreasePercent { get; set; }
        /// <summary>بلغ أحدهما أربعة أخماس الحد أو أكثر ولم يتجاوزه</summary>
        public bool IsNear { get; set; }
        /// <summary>تجاوزه أحدهما: يلزم قرار استثنائي معلل</summary>
        public bool IsOver { get; set; }
    }
}
