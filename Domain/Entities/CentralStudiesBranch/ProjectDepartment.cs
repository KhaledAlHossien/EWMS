using Domain.Entities.Identity;
using Domain.Entities.Organization;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>قسم مشارك في المشروع — تضيفه إدارة المشاريع (القسم مرة واحدة لكل مشروع)</summary>
    public class ProjectDepartment
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;

        public int AddedByUserId { get; set; }
        public User AddedBy { get; set; } = null!;
        public DateTime AddedAt { get; set; }

        public List<ProjectMember> Members { get; set; } = [];
    }
}
