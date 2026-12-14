namespace Application.DTOs.Request.ToDoLists
{
    /// <summary>تعديل بند: ما يُرسل فقط يتغيّر. لحذف الموعد أرسل ClearDueDate (يلغي التكرار معه)، ولإلغاء التكرار أرسل Repeat = 0</summary>
    public class UpdateToDoItemRequestDto
    {
        public string? Title { get; set; }
        public bool? IsDone { get; set; }
        public string? Note { get; set; }
        public bool? IsImportant { get; set; }
        /// <summary>لون البند ("" = بلا لون)</summary>
        public string? Color { get; set; }
        public DateTime? DueDate { get; set; }
        public bool ClearDueDate { get; set; }
        public int? Repeat { get; set; }
    }
}
