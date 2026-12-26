namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>تعديل تاريخ نهاية مخطط (مشروع 5، مرحلة 6، مهمة 7 — StudyEntityType) بسببه ومن عدّله</summary>
    public class StudyEndDateChangeDto
    {
        public int Id { get; set; }
        public int EntityType { get; set; }
        public string EntityTypeName { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime? OldEndDate { get; set; }
        public DateTime NewEndDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string ChangedByName { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; }
    }
}
