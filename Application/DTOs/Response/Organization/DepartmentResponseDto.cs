namespace Application.DTOs.Response.Organization
{
    public class DepartmentResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        /// <summary>نوع القسم رقماً (null = عام) واسمه العربي</summary>
        public int? Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
    }
}
