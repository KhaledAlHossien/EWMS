namespace Domain.Entities.AssignedTasks
{
    public class AssignedTaskTemplateItem
    {
        public int Id { get; set; }
        public int TemplateId { get; set; }
        public AssignedTaskTemplate Template { get; set; } = null!;
        public string Text { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }
}
