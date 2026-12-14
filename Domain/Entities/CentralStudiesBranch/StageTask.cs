using Domain.Entities.Identity;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// مهمة داخل مرحلة — منفصلة عن لوحة مهام EWMS وبنفس آلية الإسناد: عمود إسناد واحد فقط مملوء حسب TargetType (قيد CHECK).
    /// </summary>
    public class StageTask
    {
        public int Id { get; set; }

        public int StageId { get; set; }
        public ProjectStage Stage { get; set; } = null!;

        public StudyTaskTarget TargetType { get; set; }

        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        public int? OfficeId { get; set; }
        public Office? Office { get; set; }

        public int? AssigneeUserId { get; set; }
        public User? Assignee { get; set; }

        public int AssignedByUserId { get; set; }
        public User AssignedBy { get; set; } = null!;

        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }

        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }

        /// <summary>نسبة الإنجاز 0–100</summary>
        public decimal Progress { get; set; }
        /// <summary>وزن المهمة داخل مرحلتها</summary>
        public decimal Weight { get; set; }
        public StudyTaskStatus Status { get; set; }

        /// <summary>مهمة «رفع تقرير ضبط الجودة» في المرحلة الإلزامية: تكتمل برفع التقرير PDF فقط، ولا تُحذف ولا يتغير عنوانها</summary>
        public bool IsQualityReport { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
