namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>إجراء بسبب إلزامي (إعادة عقد إلى الإعداد، إلغاؤه، فسخه)</summary>
    public class SupervisionReasonDto
    {
        public string Reason { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
