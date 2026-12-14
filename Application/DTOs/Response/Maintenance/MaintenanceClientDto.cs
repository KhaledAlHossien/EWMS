namespace Application.DTOs.Response.Maintenance
{
    /// <summary>نتيجة البحث عن عميل موظف (مطابقة تامة) — بيانات دنيا فقط</summary>
    public class MaintenanceClientDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string? Phone { get; set; }
    }
}
