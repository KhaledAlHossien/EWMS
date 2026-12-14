namespace Application.DTOs.Response.ToDoLists
{
    public class ToDoLinkedTaskDto
    {
        public int Id { get; set; }
        public bool Available { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StatusAr { get; set; } = string.Empty;
        public bool IsOverdue { get; set; }
    }
}
