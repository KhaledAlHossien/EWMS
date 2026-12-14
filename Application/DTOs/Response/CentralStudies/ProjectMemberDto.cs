namespace Application.DTOs.Response.CentralStudies
{
    public class ProjectMemberDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? RoleTitle { get; set; }
        public string AssignedByName { get; set; } = string.Empty;
        public DateTime AssignedAt { get; set; }
    }
}
