namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>إعادة فتح مشروع مسلَّم كإصدار جديد (2026-12-20): السبب (إلزامي، ≤ 1000) ونهاية مخططة جديدة (اليوم أو بعده)</summary>
    public class StudyProjectReopenDto
    {
        public string Reason { get; set; } = string.Empty;
        public DateTime PlannedEndDate { get; set; }
    }
}
