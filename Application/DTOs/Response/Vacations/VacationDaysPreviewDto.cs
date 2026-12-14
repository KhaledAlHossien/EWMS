namespace Application.DTOs.Response.Vacations
{
    /// <summary>معاينة مدة الإجازة في نموذج الطلب</summary>
    public class VacationDaysPreviewDto
    {
        public int CalendarDays { get; set; }
        public int WorkingDays { get; set; }
        public int Fridays { get; set; }
        public List<PublicHolidayResponseDto> Holidays { get; set; } = new();
    }
}
