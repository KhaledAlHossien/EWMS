namespace Application.DTOs.Response.CentralStudies
{
    // ════════════════════ فرع الدراسات المركزية: المخرجات ════════════════════
    // كل تعداد يأتي رقماً مع اسمه العربي (…Name). أعلام Can… محسوبة لصلاحيات المستخدم الحالي وحالة السجل.

    public class StudyLookupDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public bool IsActive { get; set; }
    }
}
