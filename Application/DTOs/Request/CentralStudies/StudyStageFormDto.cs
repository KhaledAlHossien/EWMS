namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>مرحلة عمل — ProjectId عند الإنشاء فقط؛ مراحل المستندات لا تُنشأ ولا تُعدَّل من هنا</summary>
    public class StudyStageFormDto
    {
        public int ProjectId { get; set; }
        /// <summary>اسم المرحلة (فريد في المشروع) — لا أنواع مراحل ثابتة</summary>
        public string Name { get; set; } = string.Empty;
        public decimal Weight { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        /// <summary>
        /// مشروع الفرع الجغرافي: قسم التنسيق والارتباط دائماً (يُملأ تلقائياً إن تُرك فارغاً)؛ مشروع المركزية: أي قسم من فرعه
        /// غير التنسيق والارتباط، أو فارغ
        /// </summary>
        public int? ResponsibleDepartmentId { get; set; }
        /// <summary>عند التعديل فقط: 1 لم تبدأ أو 2 جارية (الإغلاق بـ Close)</summary>
        public int? Status { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
