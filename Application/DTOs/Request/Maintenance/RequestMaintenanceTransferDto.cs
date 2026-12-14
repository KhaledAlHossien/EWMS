namespace Application.DTOs.Request.Maintenance
{
    /// <summary>الفني يطلب تحويل طلب مسند إليه: السبب إجباري، والزميل المقترح اختياري</summary>
    public class RequestMaintenanceTransferDto
    {
        public string Reason { get; set; } = string.Empty;
        public int? SuggestedUserId { get; set; }
    }
}
