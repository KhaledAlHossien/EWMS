namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>بند مورد: لوجستي مقترح في الرد، أو مخصص في أمر البدء</summary>
    public class StudyItemFormDto
    {
        public string Item { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string? Note { get; set; }
    }
}
