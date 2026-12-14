namespace Application.DTOs.Request.AssignedTasks
{
    /// <summary>مهمة دورية: قالب + جهة + جدول</summary>
    public class SaveTaskRecurrenceRequestDto
    {
        public int TemplateId { get; set; }
        /// <summary>Department | Office | User</summary>
        public string TargetType { get; set; } = string.Empty;
        public int TargetId { get; set; }
        /// <summary>1 يومي، 2 أسبوعي، 3 شهري</summary>
        public int Frequency { get; set; }
        /// <summary>0 = الأحد … 6 = السبت (أسبوعي)</summary>
        public int? DayOfWeek { get; set; }
        /// <summary>1–31 (شهري؛ يُقصّ لآخر يوم في الشهر القصير)</summary>
        public int? DayOfMonth { get; set; }
        public int? DueAfterDays { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
