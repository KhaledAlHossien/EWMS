namespace Application.DTOs.Request.ToDoLists
{
    /// <summary>الترتيب الجديد: كل أرقام بنود القائمة بلا زيادة ولا نقص</summary>
    public class ReorderToDoItemsRequestDto
    {
        public List<int> ItemIds { get; set; } = [];
    }
}
