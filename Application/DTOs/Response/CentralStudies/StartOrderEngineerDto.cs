namespace Application.DTOs.Response.CentralStudies
{
    public class StartOrderEngineerDto
    {
        public int EngineerUserId { get; set; }
        public string EngineerName { get; set; } = string.Empty;
        public int DisciplineId { get; set; }
        public string DisciplineName { get; set; } = string.Empty;
    }
}
