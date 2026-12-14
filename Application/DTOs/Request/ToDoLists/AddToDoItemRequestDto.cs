namespace Application.DTOs.Request.ToDoLists
{
    public class AddToDoItemRequestDto
    {
        public string Title { get; set; } = string.Empty;
        public string? Note { get; set; }
        public bool IsImportant { get; set; }
        /// <summary>green | blue | purple | orange | red | gray، أو فارغ</summary>
        public string? Color { get; set; }
        public DateTime? DueDate { get; set; }
        /// <summary>1 يومي، 2 أسبوعي، 3 شهري — يحتاج DueDate (null/0 = بلا تكرار)</summary>
        public int? Repeat { get; set; }
    }
}
