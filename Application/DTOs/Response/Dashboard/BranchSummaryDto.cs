namespace Application.DTOs.Response.Dashboard
{
    public class BranchSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ManagerNames { get; set; } = string.Empty;
        public int DepartmentsCount { get; set; }
        public int OfficesCount { get; set; }
        public int EmployeesCount { get; set; }
    }
}
