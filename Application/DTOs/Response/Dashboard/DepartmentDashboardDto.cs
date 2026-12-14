namespace Application.DTOs.Response.Dashboard
{
    // ════════════════════ رئيس القسم ════════════════════

    public class DepartmentDashboardDto
    {
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string ManagerNames { get; set; } = string.Empty;

        public int OfficesCount { get; set; }
        public int EmployeesCount { get; set; }

        public List<OfficeSummaryDto> Offices { get; set; } = [];
        public List<DashboardActivityDto> RecentActivity { get; set; } = [];
    }
}
