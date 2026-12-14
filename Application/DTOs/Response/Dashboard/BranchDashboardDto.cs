namespace Application.DTOs.Response.Dashboard
{
    // ════════════════════ رئيس الفرع ════════════════════

    public class BranchDashboardDto
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string ManagerNames { get; set; } = string.Empty;

        public int DepartmentsCount { get; set; }
        public int OfficesCount { get; set; }
        public int EmployeesCount { get; set; }

        public List<DepartmentSummaryDto> Departments { get; set; } = [];
        public List<DashboardCountItemDto> EmployeesByRole { get; set; } = [];
        public List<DashboardActivityDto> RecentActivity { get; set; } = [];
    }
}
