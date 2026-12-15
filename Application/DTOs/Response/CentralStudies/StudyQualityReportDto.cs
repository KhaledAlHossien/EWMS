namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>ملف من الجدول الزمني لتنفيذ المشروع: 1 PDF (إلزامي)، 2 XML اختياري (Primavera P6 أو MS Project)</summary>
    /// <summary>تقرير ضبط الجودة (PDF) لجولة إحالة: IsCurrent = تقرير الجولة الحالية (QualityReferredAt)</summary>
    public class StudyQualityReportDto
    {
        public int Id { get; set; }
        public DateTime ReferredAt { get; set; }
        public bool IsCurrent { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }
}
