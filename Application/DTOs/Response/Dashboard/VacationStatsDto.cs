namespace Application.DTOs.Response.Dashboard
{
    public class VacationStatsDto
    {
        public string ScopeType { get; set; } = string.Empty; // All | Branch | Department | Office
        public string ScopeName { get; set; } = string.Empty;

        public int OnLeaveToday { get; set; }
        public int UpcomingLeavesCount { get; set; }   // تبدأ خلال 7 أيام
        public int PendingRequests { get; set; }       // كل الطلبات قيد الموافقة في النطاق
        public int ApprovedDaysThisMonth { get; set; }

        /// <summary>الطلبات التي تنتظر قرار صاحب النطاق (رئيس القسم: المرحلة الأولى، رئيس الفرع: النهائية)</summary>
        public string PendingStageLabel { get; set; } = string.Empty;
        public List<DashboardVacationRowDto> PendingApprovals { get; set; } = [];
        public List<DashboardVacationRowDto> OnLeave { get; set; } = [];
        public List<DashboardActionDto> RecentActions { get; set; } = [];
        public List<DashboardCountItemDto> VacationsByType { get; set; } = [];
    }
}
