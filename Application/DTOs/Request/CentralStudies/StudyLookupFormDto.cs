namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>عنصر قائمة بسيطة: نوع مرفق أو اختصاص هندسي أو جهة مستفيدة</summary>
    public class StudyLookupFormDto
    {
        public string Name { get; set; } = string.Empty;
        /// <summary>مطلوب للجهات المستفيدة فقط</summary>
        public string? Code { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
