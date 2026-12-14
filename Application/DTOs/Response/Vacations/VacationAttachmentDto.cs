namespace Application.DTOs.Response.Vacations
{
    public class VacationAttachmentDto
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public int Size { get; set; }
    }
}
