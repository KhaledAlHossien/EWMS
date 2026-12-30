namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionSettingsFormDto
    {
        /// <summary>لنظرة المؤسسة فقط؛ غيرها يعدّل إعدادات فرعه</summary>
        public int? BranchId { get; set; }
        public SupervisionTermsDto Terms { get; set; } = new();
        public int StaleProjectDays { get; set; }
        public int VisitEntryDays { get; set; }
        /// <summary>فارغة = تبقى كما هي</summary>
        public int? ContractorStartDays { get; set; }
        public int GuaranteeFirstAlertDays { get; set; }
        public int GuaranteeSecondAlertDays { get; set; }
        /// <summary>قيم التعاقد؛ فارغة = تبقى كما هي</summary>
        public SupervisionContractingSettingsDto? Contracting { get; set; }
        /// <summary>فارغ في أول حفظ (isSaved = false)</summary>
        public byte[]? RowVersion { get; set; }
    }
}
