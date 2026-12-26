namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>موظف نشط من فرع الإشراف لاختيار متابع المشروع — بلا بريد ولا هاتف ولا دور</summary>
    public class SupervisionEmployeeDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? DepartmentName { get; set; }
        public string? OfficeName { get; set; }
    }
}
