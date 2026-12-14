using Domain.Entities.Identity;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>عضو فريق المشروع — يعيّنه رئيس القسم المشارك من موظفي قسمه</summary>
    public class ProjectMember
    {
        public int ProjectDepartmentId { get; set; }
        public ProjectDepartment ProjectDepartment { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public string? RoleTitle { get; set; }

        public int AssignedByUserId { get; set; }
        public User AssignedBy { get; set; } = null!;
        public DateTime AssignedAt { get; set; }
    }
}
