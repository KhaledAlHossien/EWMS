namespace Application.DTOs.Response.SystemSettings
{
    public class MyDayNextHolidayDto
    {
        public string Name { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public int DaysLeft { get; set; }
    }
}
