namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>الرقم الرسمي لطلب شفهي وصل كتابه: يحل محل XXX في الطلب وفي كود المشروع</summary>
    public class StudyRequestOfficialNumberDto
    {
        public string RequestNumber { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
