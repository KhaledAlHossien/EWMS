namespace Application.DTOs.Response.Vacations
{
    public class VacationMonthQuotaDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int PaidUsed { get; set; }
    }
}
