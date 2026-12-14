namespace Application.DTOs.Response.Vacations
{
    public class PublicHolidayResponseDto
    {
        public int Id { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Days { get; set; }        // أيام العطلة (من–إلى شاملة)
        public int Fridays { get; set; }     // منها أيام جمعة أصلاً (لا تغيّر شيئاً في الحساب)
    }
}
