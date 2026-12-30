namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>أثر أمر التغيير أثناء تعبئة نموذجه، بلا حفظ</summary>
    public class SupervisionChangePreviewDto : SupervisionChangeCalculationDto
    {
        /// <summary>ما يمنع إرساله للتوقيع كما هو (تجاوز الحد بلا قرار…)؛ null = لا مانع في أرقامه</summary>
        public string? Problem { get; set; }
        public List<string> Warnings { get; set; } = [];
    }
}
