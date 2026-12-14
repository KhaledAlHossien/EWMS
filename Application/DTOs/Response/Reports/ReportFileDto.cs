namespace Application.DTOs.Response.Reports
{
    public class ReportFileDto
    {
        public byte[] Content { get; set; } = [];
        public string FileName { get; set; } = string.Empty;
    }
}
