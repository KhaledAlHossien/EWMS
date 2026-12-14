namespace Application.DTOs.Request.Maintenance
{
    /// <summary>قرار رئيس القسم: القبول ينقل الطلب إلى UserId (أو المقترح إن لم يُحدَّد)، والرفض مع ملاحظة</summary>
    public class DecideMaintenanceTransferDto
    {
        public bool Approve { get; set; }
        public int? UserId { get; set; }
        public string? Note { get; set; }
    }
}
