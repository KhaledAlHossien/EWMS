namespace Application.DTOs.Response.SystemSettings
{
    public class MyDayHolidayDto
    {
        public string Name { get; set; } = string.Empty;
        public DateOnly EndDate { get; set; }
    }
}
