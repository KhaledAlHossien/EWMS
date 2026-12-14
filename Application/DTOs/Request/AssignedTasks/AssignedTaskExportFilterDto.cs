namespace Application.DTOs.Request.AssignedTasks
{
    /// <summary>فلاتر تصدير المهام وإحصائياتها</summary>
    public class AssignedTaskExportFilterDto
    {
        public string Mode { get; set; } = "incoming";
        /// <summary>المنجزة المعروضة: آخر كم يوماً (الافتراضي 30)</summary>
        public int? DoneDays { get; set; }
        public string? Q { get; set; }
        public string? Priority { get; set; }
        public bool OverdueOnly { get; set; }
        public DateTime? DueFrom { get; set; }
        public DateTime? DueTo { get; set; }
    }
}
