namespace Application.DTOs.Response.CentralStudies
{
    public class StudyScheduleFileDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }
}
