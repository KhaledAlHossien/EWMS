namespace Application.DTOs.Request.CentralStudies
{
    public class ArchitecturalVersionFormDto
    {
        public DateTime VersionDate { get; set; }
        public string? Content { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
