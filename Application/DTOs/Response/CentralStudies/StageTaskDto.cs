namespace Application.DTOs.Response.CentralStudies
{
    public class StageTaskDto
    {
        public int Id { get; set; }
        public int StageId { get; set; }
        public string StageName { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public int TargetType { get; set; }
        public string TargetTypeName { get; set; } = string.Empty;
        public string TargetName { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public int? OfficeId { get; set; }
        public int? AssigneeUserId { get; set; }
        public string AssignedByName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        public decimal Progress { get; set; }
        public decimal Weight { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public bool CanEdit { get; set; }
        public bool CanUpdateProgress { get; set; }
        /// <summary>تعديل تاريخ نهاية المهمة بسبب (StudyTasks/EndDate): CanEdit والمهمة غير منجزة</summary>
        public bool CanChangeEndDate { get; set; }
        /// <summary>الحذف: CanEdit وليست مهمة رفع تقرير ضبط الجودة (الإلزامية لا تُحذف)</summary>
        public bool CanDelete { get; set; }

        /// <summary>
        /// مهمة «رفع تقرير ضبط الجودة» الإلزامية (2026-12-10): تكتمل برفع التقرير PDF (StudyTasks/QualityReport/{id})، ولا تُنجَز يدوياً
        /// دونه، ولا تُحذف ولا يتغير عنوانها
        /// </summary>
        public bool IsQualityReport { get; set; }
        /// <summary>تقرير الجولة الحالية (null = لم يُرفع بعد) — لمهمة التقرير فقط</summary>
        public StudyQualityReportDto? QualityReport { get; set; }
        /// <summary>رفع التقرير أو استبداله: المكلَّف بالمهمة (UpdateStudyTaskProgress)، والمشروع جارٍ عند ضبط الجودة، والمرحلة مفتوحة</summary>
        public bool CanUploadReport { get; set; }
    }
}
