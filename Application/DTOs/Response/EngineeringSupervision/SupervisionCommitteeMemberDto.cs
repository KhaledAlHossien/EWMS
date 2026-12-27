namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionCommitteeMemberDto
    {
        /// <summary>null = اسم من خارج النظام</summary>
        public int? UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Role { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string? JobTitle { get; set; }
    }
}
