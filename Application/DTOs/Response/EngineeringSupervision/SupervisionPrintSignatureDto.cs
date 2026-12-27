namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>مربع توقيع في ورقة مطبوعة</summary>
    public class SupervisionPrintSignatureDto
    {
        public SupervisionSignatureDto Signature { get; set; } = new();
        public string? DecidedAtHijri { get; set; }
        /// <summary>صورة التوقيع كما كانت وقت القرار؛ null = لم يوقّع بعد أو وقّع بلا صورة محفوظة (مربع فارغ)</summary>
        public string? Image { get; set; }
    }
}
