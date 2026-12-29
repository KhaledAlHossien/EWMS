namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>بند في بطاقة تحقق وإجابته</summary>
    public class SupervisionChecklistAnswerDto
    {
        public int ItemId { get; set; }
        public string Text { get; set; } = string.Empty;
        /// <summary>null = لم يُفحص</summary>
        public bool? IsAvailable { get; set; }
        public string? Note { get; set; }
    }
}
