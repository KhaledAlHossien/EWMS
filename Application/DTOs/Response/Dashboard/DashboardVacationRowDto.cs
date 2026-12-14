namespace Application.DTOs.Response.Dashboard
{
    // ════════════════════ صفحة إحصائيات الإجازات (للرؤساء) ════════════════════

    public class DashboardVacationRowDto
    {
        public int Id { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string OfficeName { get; set; } = string.Empty;
        public string VacationTypeName { get; set; } = string.Empty;
        public DateTime StartVac { get; set; }
        public DateTime EndVac { get; set; }
        public int VacDayCount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string StatusAr { get; set; } = string.Empty;
        public bool IsPaid { get; set; }
        public int PaidDays { get; set; }
        public int UnpaidDays { get; set; }
        public string PaymentStatusAr { get; set; } = string.Empty;
    }
}
