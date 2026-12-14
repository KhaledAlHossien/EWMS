namespace Application.DTOs.Request.ToDoLists
{
    /// <summary>إضافة عدة بنود دفعة واحدة (كل عنصر بند)</summary>
    public class BulkAddToDoItemsRequestDto
    {
        public List<string> Titles { get; set; } = [];
    }
}
