namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>توقيع في نموذج مطبوع: الصورة هي نسخة التوقيع المحفوظة وقت القرار (Data URL)، وnull تعني مربعاً فارغاً</summary>
    public class StudyPrintSignatureDto
    {
        public int SignerRole { get; set; }
        public string SignerRoleName { get; set; } = string.Empty;
        public int Decision { get; set; }
        public string DecisionName { get; set; } = string.Empty;
        public string? SignerName { get; set; }
        public string? JobTitle { get; set; }
        public DateTime? DecidedAt { get; set; }
        public string? DecidedAtHijri { get; set; }
        public string? Note { get; set; }
        public string? Image { get; set; }
    }
}
