namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>
    /// الجدول الزمني لتنفيذ المشروع مقروءاً من ملف XML (Primavera P6 أو MS Project) للعرض التفاعلي. التواريخ كما في الملف (محلية بلا منطقة زمنية).
    /// TaskCount العدد الكلي؛ Truncated = أكثر من 10000 مهمة فأُعيد أولها.
    /// </summary>
    public class StudyScheduleTimelineDto
    {
        /// <summary>صيغة الملف: «Primavera P6» أو «MS Project»</summary>
        public string Format { get; set; } = string.Empty;
        public string? Title { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? FinishDate { get; set; }
        /// <summary>تاريخ الحالة (Status Date في MS Project، Data Date في P6): حتى متى حُدِّث الإنجاز، إن وُجد</summary>
        public DateTime? StatusDate { get; set; }
        public int TaskCount { get; set; }
        public bool Truncated { get; set; }
        public List<StudyScheduleTaskDto> Tasks { get; set; } = [];
    }
}
