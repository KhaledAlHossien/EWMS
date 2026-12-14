namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>
    /// موظف في قوائم اختيار فرع الدراسات (مدير المشروع، المهندسون، أعضاء الفريق) — موظف نشط من فرع الدراسة،
    /// بلا بريد ولا هاتف ولا رقم ذاتي ولا دور.
    /// </summary>
    public class StudyEmployeeDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public int? OfficeId { get; set; }
        public string? OfficeName { get; set; }
    }
}
