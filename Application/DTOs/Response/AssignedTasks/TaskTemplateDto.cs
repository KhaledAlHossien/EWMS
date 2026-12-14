namespace Application.DTOs.Response.AssignedTasks
{
    public class TaskTemplateDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string PriorityAr { get; set; } = string.Empty;
        public int? DefaultDueDays { get; set; }
        public List<string> Items { get; set; } = [];
    }
}
