namespace Application.DTOs.Response.ToDoLists
{
    public class ToDoTodayDto
    {
        public int OverdueCount { get; set; }
        public int TodayCount { get; set; }
        public List<ToDoTodayItemDto> Items { get; set; } = [];
    }
}
