namespace Application.DTOs.Response.CentralStudies
{
    public class StudyScheduleTaskDto
    {
        /// <summary>المعرّف الثابت في الملف (تشير إليه الارتباطات)؛ عقدة WBS من P6 بسالب معرّفها</summary>
        public int Uid { get; set; }
        /// <summary>رقم السطر (ترتيب العرض)</summary>
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>رمز WBS (MS Project، وعُقد P6)، أو رمز النشاط Activity ID في P6</summary>
        public string? Wbs { get; set; }
        /// <summary>1 = أعلى مستوى؛ المهمة التلخيصية أب ما يليها بمستوى أعمق</summary>
        public int OutlineLevel { get; set; }
        public DateTime? Start { get; set; }
        public DateTime? Finish { get; set; }
        public DateTime? ActualStart { get; set; }
        public DateTime? ActualFinish { get; set; }
        /// <summary>الخط الأساسي (Baseline 0) إن حُفظ في الملف</summary>
        public DateTime? BaselineStart { get; set; }
        public DateTime? BaselineFinish { get; set; }
        /// <summary>المدة بأيام العمل</summary>
        public decimal DurationDays { get; set; }
        public int PercentComplete { get; set; }
        public bool IsSummary { get; set; }
        public bool IsMilestone { get; set; }
        public bool IsCritical { get; set; }
        /// <summary>أسماء الموارد المسندة مفصولة بـ «، »</summary>
        public string? Resources { get; set; }
        public string? Notes { get; set; }
        public List<StudySchedulePredecessorDto> Predecessors { get; set; } = [];
    }
}
