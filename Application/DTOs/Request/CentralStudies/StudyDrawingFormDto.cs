namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>مخطط — ProjectId و Kind عند الإنشاء فقط (1 معماري، 2 إنشائي، 3 كهرباء وميكانيك، 4 داخلي، 5 تقني)</summary>
    public class StudyDrawingFormDto
    {
        public int ProjectId { get; set; }
        public int Kind { get; set; }
        public string Name { get; set; } = string.Empty;
        public string DrawingNumber { get; set; } = string.Empty;
        public DateTime DrawingDate { get; set; }
        public string? Description { get; set; }
        /// <summary>عند الإنشاء ولنظرة المؤسسة فقط: القسم المُصدِر (غيرهم يصدر المخطط باسم قسمه)</summary>
        public int? DepartmentId { get; set; }
        /// <summary>لغير المعماري: نسخة معمارية معتمدة من المشروع نفسه</summary>
        public int? BasedOnVersionId { get; set; }
        /// <summary>عند التعديل فقط: 1 قيد الإعداد أو 2 بانتظار المراجعة (الاعتماد بالمراجعة أو CDA)</summary>
        public int? Status { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
