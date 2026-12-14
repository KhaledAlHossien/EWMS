namespace Application.DTOs.Request.ToDoLists
{
    /// <summary>إضافة مهمة من لوحة المهام إلى القائمة كبند مرتبط بها</summary>
    public class AddTaskToToDoListRequestDto
    {
        public int TaskId { get; set; }
    }
}
