namespace Application.DTOs.Response.CentralStudies
{
    public class StudyItemDto
    {
        public int Id { get; set; }
        public string Item { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string? Note { get; set; }
    }
}
