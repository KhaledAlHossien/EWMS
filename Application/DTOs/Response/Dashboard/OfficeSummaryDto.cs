namespace Application.DTOs.Response.Dashboard
{
    public class OfficeSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ManagerNames { get; set; } = string.Empty;
        public int EmployeesCount { get; set; }
    }
}
