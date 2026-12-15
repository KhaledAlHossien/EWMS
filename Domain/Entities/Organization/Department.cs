using Domain.Enums.Organization;

namespace Domain.Entities.Organization
{
    public class Department
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public required int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;
        public string Description { get; set; } = string.Empty;

        /// <summary>نوع القسم؛ null = عام (أقسام الفروع الأخرى). الأسماء والفحوص في Application.Common.DepartmentKinds</summary>
        public DepartmentKind? Kind { get; set; }
    }
}
