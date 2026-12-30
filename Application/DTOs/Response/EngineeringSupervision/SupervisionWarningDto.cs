namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>إنذار مقاول: رأس الوثيقة، والمخالفة والمطلوب والمهلة</summary>
    public class SupervisionWarningDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        public int Reason { get; set; }
        public string ReasonName { get; set; } = string.Empty;
        public string RequiredAction { get; set; } = string.Empty;
        public DateTime Deadline { get; set; }
        /// <summary>ما بقي من المهلة لإنذار معتمد (سالب = فاتت)؛ null = لم يُعتمد</summary>
        public int? DaysLeft { get; set; }
        /// <summary>ترتيبه بين إنذارات العقد المعتمدة (الإنذار الثاني…)؛ ولما لم يُعتمد: ترتيبه إن اعتُمد الآن</summary>
        public int Sequence { get; set; }
    }
}
