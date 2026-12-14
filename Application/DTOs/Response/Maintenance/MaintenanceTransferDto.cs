namespace Application.DTOs.Response.Maintenance
{
    /// <summary>خيار في قائمة الفنيين (لفلتر البحث بالفني)</summary>
    /// <summary>طلب تحويل طلب صيانة</summary>
    public class MaintenanceTransferDto
    {
        public int Id { get; set; }
        public int MaintenanceRequestId { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public int RequestedById { get; set; }
        public string RequestedByName { get; set; } = string.Empty;
        public int? SuggestedUserId { get; set; }
        public string? SuggestedUserName { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusAr { get; set; } = string.Empty;
        public string? DecidedByName { get; set; }
        public string? NewUserName { get; set; }
        public string? DecisionNote { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? DecidedAt { get; set; }
    }
}
