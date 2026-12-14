namespace Application.DTOs.Response.Vacations
{
    public class VacationContextItemDto
    {
        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string VacationTypeName { get; set; } = string.Empty;
        public DateTime StartVac { get; set; }
        public DateTime EndVac { get; set; }
        public int VacDayCount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string StatusAr { get; set; } = string.Empty;
    }
}
