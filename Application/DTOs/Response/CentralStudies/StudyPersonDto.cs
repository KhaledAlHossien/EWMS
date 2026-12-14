namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>موظف في «من يوقّع أو يصدر التالي»: الاسم والقسم والمسمّى فقط</summary>
    public class StudyPersonDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        /// <summary>رقم القسم (لتصفية القوائم بالرقم لا بالاسم، مثل أقسام التنسيق والارتباط)</summary>
        public int? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public string? JobTitle { get; set; }
    }
}
