namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionActivityLogDto
    {
        public int Id { get; set; }
        public int EntityType { get; set; }
        public string EntityTypeName { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public int Action { get; set; }
        public string ActionName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Details { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
