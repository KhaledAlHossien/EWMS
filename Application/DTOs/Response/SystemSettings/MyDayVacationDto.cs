namespace Application.DTOs.Response.SystemSettings
{
    public class MyDayVacationDto
    {
        public string VacationType { get; set; } = string.Empty;
        public DateOnly EndDate { get; set; }
        /// <summary>أيام العمل في الإجازة (VacDayCount)</summary>
        public int Days { get; set; }
    }
}
