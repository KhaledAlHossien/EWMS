namespace Application.DTOs.Request.Maintenance
{
    // ==================== طلب الصيانة ====================
    // الفني (UserId) والقسم لا يُرسلان: يُؤخذان من المستخدم الحالي عند الإنشاء.
    // الجهاز يُختار من أجهزة الصيانة الموجودة (يُضاف أولاً من MaintenanceDevices إن كان جديداً).
    public class SaveMaintenanceRequestDto
    {
        /// <summary>العميل موظف (من ClientLookup) أو null لعميل من خارج المؤسسة؛ اسم الموظف يُؤخذ من حسابه</summary>
        public int? ClientUserId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string ClientPhone { get; set; } = string.Empty;
        public int DeviceMaintenanceId { get; set; }
        /// <summary>
        /// الفني المسؤول عند الإنشاء فقط (null = من يسجّل الطلب). اختيار غيره يحتاج AssignMaintenanceRequest وموظفاً من قسمه.
        /// يُتجاهل في التعديل — النقل بعد الإنشاء عبر Assign/{id} أو طلب تحويل.
        /// </summary>
        public int? AssigneeId { get; set; }
        public int DamageTypeId { get; set; }
        public string Accessories { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int MaintenanceRequestStatusId { get; set; }
        // أوقات البدء والإنجاز تُسجَّل تلقائياً من مرحلة الحالة (لا تُرسل)
    }
}
