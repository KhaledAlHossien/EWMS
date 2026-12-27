namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>
    /// محضر استلام مؤقت أو نهائي: رأس الوثيقة (وفي تفاصيلها لجنته في members، وتواقيعه ومخالصات الأقسام في signatures) وكشفه
    /// </summary>
    public class SupervisionAcceptanceDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();

        /// <summary>قرار تشكيل لجنته (رقم ورقته وإلا رقم النظام)</summary>
        public int CommitteeDocumentId { get; set; }
        public string CommitteeNumber { get; set; } = string.Empty;
        public DateTime CommitteeDate { get; set; }
        public int CommitteeStatus { get; set; }
        public string CommitteeStatusName { get; set; } = string.Empty;

        public DateTime InspectionDate { get; set; }
        public int Result { get; set; }
        public string ResultName { get; set; } = string.Empty;
        public string? CommitteeNotes { get; set; }

        /// <summary>فترة الضمان: في المؤقت كما حددها، وفي النهائي ما سُجّل على العقد</summary>
        public DateTime? WarrantyStart { get; set; }
        public DateTime? WarrantyEnd { get; set; }
        /// <summary>مدة الضمان في العقد بالأشهر</summary>
        public int WarrantyMonths { get; set; }
        public string? ContractorSignerName { get; set; }
        public string? OwnerDelegateName { get; set; }
        public string? ClaimNumber { get; set; }
        public DateTime? ClaimDate { get; set; }

        /// <summary>كتاب انتهاء أعمال العقد (رقم ورقته وإلا رقم النظام)</summary>
        public string? EndOfWorksNumber { get; set; }
        public DateTime? EndOfWorksDate { get; set; }
        /// <summary>للنهائي: محضر الاستلام المؤقت للعقد</summary>
        public string? ProvisionalNumber { get; set; }
        public DateTime? ProvisionalDate { get; set; }

        /// <summary>مجموع ما كتبته الأقسام من حسوم في مخالصاتها، بعملة العقد</summary>
        public decimal DeductionsTotal { get; set; }
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
    }
}
