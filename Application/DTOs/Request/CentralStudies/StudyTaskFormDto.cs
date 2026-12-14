namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>مهمة مرحلة — StageId عند الإنشاء فقط. يُملأ عمود الإسناد المطابق لـ TargetType فقط</summary>
    public class StudyTaskFormDto
    {
        public int StageId { get; set; }
        /// <summary>1 قسم مشارك، 2 مكتب من قسم مشارك، 3 عضو في فريق المشروع</summary>
        public int TargetType { get; set; }
        public int? DepartmentId { get; set; }
        public int? OfficeId { get; set; }
        public int? AssigneeUserId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public decimal Weight { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
