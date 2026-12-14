namespace Application.DTOs.Response.Dashboard
{
    /// <summary>آخر ما حدث على طلبات الإجازة — مستنتج من حالة الطلب وتاريخ آخر تحديث</summary>
    public class DashboardActionDto
    {
        public int VacationId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty; // Submitted | Forwarded | Approved | Rejected | Cancelled
        public string Action { get; set; } = string.Empty;
        public string? ByName { get; set; }
        public DateTime Date { get; set; }
    }
}
