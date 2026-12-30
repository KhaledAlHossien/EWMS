namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>عقد الوثيقة كما يُعرض معها</summary>
    public class SupervisionDocumentContractDto
    {
        public int Id { get; set; }
        public string? Number { get; set; }
        public string Title { get; set; } = string.Empty;
        public string ContractorName { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime? ContractDate { get; set; }
        public DateTime? CertifiedDate { get; set; }
        /// <summary>الأصلية، وما أضافته أوامر التغيير المعتمدة أو أنقصته، والمدة الآن</summary>
        public int DurationDays { get; set; }
        public int ExtensionDays { get; set; }
        public int CurrentDurationDays => DurationDays + ExtensionDays;
        public DateTime? CommencementDate { get; set; }
        /// <summary>المباشرة + المدة الآن</summary>
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        /// <summary>فترة الضمان بعد الاستلام المؤقت</summary>
        public DateTime? WarrantyStart { get; set; }
        public DateTime? WarrantyEnd { get; set; }
    }
}
