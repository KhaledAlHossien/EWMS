namespace Application.DTOs.Request.AssignedTasks
{
    /// <summary>قالب مهمة شخصي (إنشاء/تعديل)</summary>
    public class SaveTaskTemplateRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Priority { get; set; } = 2;
        /// <summary>مدة التسليم بالأيام من الإنشاء (null = بلا موعد)</summary>
        public int? DefaultDueDays { get; set; }
        public List<string> Items { get; set; } = [];
    }
}
