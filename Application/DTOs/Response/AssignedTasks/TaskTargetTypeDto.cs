namespace Application.DTOs.Response.AssignedTasks
{
    public class TaskTargetTypeDto
    {
        public string Value { get; set; } = string.Empty; // Department | Office | User
        public string Label { get; set; } = string.Empty;
    }
}
