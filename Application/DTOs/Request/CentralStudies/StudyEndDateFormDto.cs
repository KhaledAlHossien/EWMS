namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>تعديل تاريخ النهاية المخطط لمشروع أو مرحلة أو مهمة (2026-12-20): التاريخ الجديد وسبب إلزامي (≤ 500)</summary>
    public class StudyEndDateFormDto
    {
        public DateTime EndDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
