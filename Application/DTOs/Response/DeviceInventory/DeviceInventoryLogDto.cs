namespace Application.DTOs.Response.DeviceInventory
{
    public class DeviceInventoryLogDto
    {
        public int Id { get; set; }
        public int Action { get; set; }
        public string ActionAr { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
