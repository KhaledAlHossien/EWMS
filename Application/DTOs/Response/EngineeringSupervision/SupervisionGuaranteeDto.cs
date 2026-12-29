namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionGuaranteeDto
    {
        public int Id { get; set; }
        /// <summary>تأمين عقد: بياناته؛ وتأمين عرض: فارغة وتحل محلها بيانات العرض وعمليته</summary>
        public int? ContractId { get; set; }
        public string? ContractNumber { get; set; }
        public string? ContractTitle { get; set; }
        public int? ContractStatus { get; set; }
        public int? BidId { get; set; }
        public int? BidStatus { get; set; }
        public int? TenderId { get; set; }
        public string? TenderNumber { get; set; }
        public string? TenderTitle { get; set; }
        public int? TenderStatus { get; set; }
        public string ContractorName { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public int ProjectStatus { get; set; }
        public int BranchId { get; set; }

        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public int Form { get; set; }
        public string FormName { get; set; } = string.Empty;
        public string? Number { get; set; }
        public string? BankName { get; set; }
        public decimal Amount { get; set; }
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        /// <summary>للمحجوزة التي لها تاريخ انتهاء: الأيام الباقية (سالب = منتهية)</summary>
        public int? DaysToExpiry { get; set; }
        /// <summary>دخلت مدة التنبيه الأول في الإعدادات أو انتهت</summary>
        public bool ExpiringSoon { get; set; }

        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime? DecisionDate { get; set; }
        public string? DecisionReason { get; set; }
        public string? DecidedByName { get; set; }
        public int AttachmentsCount { get; set; }

        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public bool CanEdit { get; set; }
        /// <summary>إضافة مرفقاته (صورة الكفالة أو كتاب الإفراج) ما دام المشروع مفتوحاً</summary>
        public bool CanAttach { get; set; }
        public bool CanDelete { get; set; }
        /// <summary>الحالات التي يستطيع تقريرها الآن (2 إفراج، 3 مصادرة، 1 تراجع عن القرار)</summary>
        public List<int> AllowedStatuses { get; set; } = [];
        /// <summary>تأمين نهائي لعقد لم يُستلم نهائياً، أو تأمين عرض ما زال في العملية: الإفراج عنه يحتاج سبباً</summary>
        public bool ReleaseNeedsReason { get; set; }
    }
}
