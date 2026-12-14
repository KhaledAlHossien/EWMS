namespace Application.DTOs.Response.Vacations
{
    public class VacationSegmentDto
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsPaid { get; set; }
        public int Days { get; set; }
    }
}
