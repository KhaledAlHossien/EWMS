namespace Application.DTOs.Response.Dashboard
{
    // ════════════════════ مدير النظام: المؤسسة ════════════════════

    public class OverviewDashboardDto
    {
        public int BranchesCount { get; set; }
        public int DepartmentsCount { get; set; }
        public int OfficesCount { get; set; }
        public int EmployeesCount { get; set; }

        public List<BranchSummaryDto> Branches { get; set; } = [];
        public List<DashboardCountItemDto> EmployeesByRole { get; set; } = [];
        public List<DashboardActivityDto> RecentActivity { get; set; } = [];
    }
}
