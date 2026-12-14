namespace Application.DTOs.Response.CentralStudies
{
    public class ResponseStaffDto
    {
        public int DisciplineId { get; set; }
        public string DisciplineName { get; set; } = string.Empty;
        public int StaffCount { get; set; }
    }
}
