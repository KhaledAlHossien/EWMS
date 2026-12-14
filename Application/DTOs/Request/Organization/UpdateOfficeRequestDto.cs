namespace Application.DTOs.Request.Organization
{
    public class UpdateOfficeRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
    }
}
