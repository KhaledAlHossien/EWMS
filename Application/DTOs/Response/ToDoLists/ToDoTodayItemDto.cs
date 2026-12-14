namespace Application.DTOs.Response.ToDoLists
{
    /// <summary>«مهامي اليوم»: بنود قوائمي غير المنجزة المستحقة اليوم أو المتأخرة</summary>
    public class ToDoTodayItemDto : ToDoItemResponseDto
    {
        public string ListName { get; set; } = string.Empty;
        public string ListColor { get; set; } = string.Empty;
        public string ListIcon { get; set; } = string.Empty;
    }
}
