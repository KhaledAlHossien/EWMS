namespace Application.DTOs.Response.Dashboard
{
    // ════════════════════ الموظف ════════════════════

    public class EmployeeDashboardDto
    {
        public string FullName { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string OfficeName { get; set; } = string.Empty;
        public DateTime JoinedAt { get; set; }

        public bool CanRequestVacation { get; set; }
        public int PaidDaysLimitPerMonth { get; set; }
        public int PaidDaysLeftThisMonth { get; set; }

        /// <summary>زملاء المكتب (أو القسم لمن لا مكتب له)</summary>
        public string TeamName { get; set; } = string.Empty;
        public List<TeamMemberDto> Team { get; set; } = [];
    }
}
