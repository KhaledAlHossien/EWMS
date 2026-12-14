namespace Application.DTOs.Request.AssignedTasks
{
    public class UpdateAssignedTaskRequestDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Priority { get; set; } = 2;
        public DateTime? DueDate { get; set; }
    }
}
