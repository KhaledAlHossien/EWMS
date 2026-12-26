namespace Application.DTOs.Response.CentralStudies
{
    public class ProjectStageDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// مرحلة المستند (0 = مرحلة عمل): 1 الطلب، 2 التكليف، 3 الرد، 5 معاملة الديوان، 4 أمر البدء — تُنشأ مغلقة مع المشروع،
        /// لا تُعدَّل ولا تُحذف ولا يُعاد فتحها، ولا تدخل في نسبة الإنجاز
        /// </summary>
        public int LinkedDocument { get; set; }
        public string LinkedDocumentName { get; set; } = string.Empty;
        /// <summary>مرحلة من خطوة ضبط الجودة: يديرها قسم ضبط الجودة وحده، وتبقى آخر المراحل</summary>
        public bool IsQualityControl { get; set; }
        /// <summary>مرحلة «تقرير ضبط الجودة» الإلزامية: تُنشأ عند الإحالة إلى الجودة، لا تُحذف ولا يتغير اسمها</summary>
        public bool IsQualityReport { get; set; }
        /// <summary>
        /// إصدار المشروع الذي تُحسب فيه المرحلة: تدخل في نسبة الإنجاز وسقف الأوزان حين يساوي version المشروع
        /// (مرحلة إصدار سابق أُعيد فتحها تنتقل إلى الإصدار الحالي)
        /// </summary>
        public int ProjectVersion { get; set; }
        public int SortOrder { get; set; }
        public decimal Weight { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public decimal Progress { get; set; }
        public int? ResponsibleDepartmentId { get; set; }
        public string? ResponsibleDepartmentName { get; set; }
        public string? ClosedByName { get; set; }
        public DateTime? ClosedAt { get; set; }
        public int TasksTotal { get; set; }
        public int TasksDone { get; set; }
        /// <summary>يضيف المستخدم مهمة في هذه المرحلة: القسم المسؤول عنها فقط (أو مدير النظام)، والمشروع والمرحلة مفتوحان</summary>
        public bool CanAddTask { get; set; }
        /// <summary>تعديل تاريخ نهاية المرحلة بسبب (StudyStages/EndDate): مرحلة عمل أو جودة غير مغلقة لمن يدير مراحل الخطوة الحالية</summary>
        public bool CanChangeEndDate { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
