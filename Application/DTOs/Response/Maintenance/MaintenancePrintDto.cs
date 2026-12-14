namespace Application.DTOs.Response.Maintenance
{
    /// <summary>
    /// بيانات الطباعة: إيصال الاستلام وورقة التسليم. بعد التسليم (Delivered) يُطبع الموقّع وتوقيعه كما ثُبِّتا لحظة التسليم؛
    /// قبله يُعرض اسم الموقّع المتوقع بلا توقيع.
    /// </summary>
    public class MaintenancePrintDto
    {
        public MaintenanceRequestResponseDto Request { get; set; } = new();
        public string ManagerName { get; set; } = string.Empty;
        public string? ManagerSignature { get; set; }
        public bool Delivered { get; set; }
        public DateTime? DeliveredAt { get; set; }
    }
}
