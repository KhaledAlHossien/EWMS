namespace Application.DTOs.Response.Dashboard
{
    // ════════════════════ رئيس المكتب ════════════════════

    public class OfficeDashboardDto
    {
        public int OfficeId { get; set; }
        public string OfficeName { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string ManagerNames { get; set; } = string.Empty;

        public int EmployeesCount { get; set; }

        public List<OfficeMemberDto> Members { get; set; } = [];
        public List<DashboardActivityDto> RecentActivity { get; set; } = [];
    }
}
