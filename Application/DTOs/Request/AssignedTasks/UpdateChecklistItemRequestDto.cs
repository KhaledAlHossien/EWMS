namespace Application.DTOs.Request.AssignedTasks
{
    /// <summary>تعديل بند: التعليم (isDone) و/أو النص (للمُسنِد)</summary>
    public class UpdateChecklistItemRequestDto
    {
        public bool? IsDone { get; set; }
        public string? Text { get; set; }
    }
}
