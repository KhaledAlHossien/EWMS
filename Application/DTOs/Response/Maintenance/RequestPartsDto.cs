namespace Application.DTOs.Response.Maintenance
{
    /// <summary>قطع طلب الصيانة + تكلفة الجهاز على مدى عمره</summary>
    public class RequestPartsDto
    {
        public List<MaintenanceRequestPartDto> Items { get; set; } = [];
        public decimal Total { get; set; }

        /// <summary>تكلفة قطع الجهاز في كل طلباته</summary>
        public decimal DeviceLifetimeCost { get; set; }

        /// <summary>يملك الصرف على هذا الطلب الآن (الصلاحية، النطاق، والطلب مفتوح وله قسم)</summary>
        public bool CanIssue { get; set; }
    }
}
