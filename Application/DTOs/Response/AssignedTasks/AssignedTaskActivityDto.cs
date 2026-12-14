namespace Application.DTOs.Response.AssignedTasks
{
    public class AssignedTaskActivityDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty; // Created | StatusChanged | Comment | Delegated | Edited
        public string Text { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
