namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>
    /// مخطط في صفحة الطباعة والأرشفة: ملفاته المرفوعة عليه، وللمعماري ملفات النسخة التي تُطبع
    /// (آخر نسخة معتمدة، وإلا آخر نسخة مع حالتها). Previewable في الملف = يُطبع من المتصفح (PDF والصور)، والباقي يُنزَّل.
    /// </summary>
    public class StudyArchiveDrawingDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DrawingNumber { get; set; } = string.Empty;
        public DateTime DrawingDate { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public int? VersionId { get; set; }
        public string? VersionLabel { get; set; }
        public int? VersionStatus { get; set; }
        public string? VersionStatusName { get; set; }
        public List<StudyAttachmentDto> Files { get; set; } = [];
    }
}
