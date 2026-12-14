namespace Application.DTOs.Request.Maintenance
{
    // ==================== مهمة الصيانة ====================
    public class SaveMaintenanceTaskDto
    {
        /// <summary>
        /// الموظف الموجَّهة إليه المهمة (عند الإنشاء فقط): رئيس القسم يختار من موظفي قسمه.
        /// فارغ = المهمة لمن سجّلها. بعد الإنشاء يُغيَّر الموظف بـ Assign/{id}.
        /// </summary>
        public int? AssigneeId { get; set; }

        public string TaskLocation { get; set; } = string.Empty;
        public string RequestingParty { get; set; } = string.Empty;
        public string RequiredWork { get; set; } = string.Empty;
        public string CompletedWorks { get; set; } = string.Empty;
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
