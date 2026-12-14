namespace Application.DTOs.Response.CentralStudies
{
    public class StudyRequestDto : StudyDocumentDtoBase
    {
        public int Id { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        /// <summary>طلب شفهي: RequestNumber = XXX إلى أن يُسجَّل الرقم الرسمي (CanSetOfficialNumber)</summary>
        public bool IsVerbal { get; set; }
        public DateTime RequestDate { get; set; }
        public int Urgency { get; set; }
        public string UrgencyName { get; set; } = string.Empty;
        public string? DiwanRequestNumber { get; set; }
        public string? MinistryArchiveNumber { get; set; }
        public DateTime? MinistryArchiveDate { get; set; }
        public string? AdminArchiveNumber { get; set; }
        public DateTime? AdminArchiveDate { get; set; }
        public string? BeneficiaryArchiveNumber { get; set; }
        public DateTime? AddedDate { get; set; }
        public string? EntityCode { get; set; }
        public int? MainBeneficiaryId { get; set; }
        public string MainBeneficiary { get; set; } = string.Empty;
        /// <summary>null مع اسم = نص قديم أُدخل قبل جدول الجهات الفرعية</summary>
        public int? SubBeneficiaryId { get; set; }
        public string? SubBeneficiary { get; set; }
        public string GovernorateCode { get; set; } = string.Empty;
        public string GovernorateName { get; set; } = string.Empty;
        public string? Area { get; set; }
        public string? CityOrVillage { get; set; }
        public string? PropertyNature { get; set; }
        public int WorkType { get; set; }
        public string WorkTypeName { get; set; } = string.Empty;
        public string? FollowerName { get; set; }
        public string? FollowerPhone { get; set; }
        public string? Notes { get; set; }
        public int? SiteId { get; set; }
        public string? SiteName { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        /// <summary>فرع الدراسة: رمزه أول كود المشروع، ومساره يحدد الخطوة التالية</summary>
        public int StudyBranchId { get; set; }
        public int StudyBranchCode { get; set; }
        public string StudyBranchName { get; set; } = string.Empty;
        public int Track { get; set; }
        public string TrackName { get; set; } = string.Empty;
        /// <summary>يمكن إصدار تكليف له الآن (معتمد وبلا تكليف؛ تكليف طلب الفرع الجغرافي لموظفي التنسيق والارتباط)</summary>
        public bool CanCreateAssignment { get; set; }
        /// <summary>طلب شفهي غير ملغى ولدى المستخدم EditStudyRequest: يسجّل رقمه الرسمي (PUT StudyRequests/OfficialNumber/{id})</summary>
        public bool CanSetOfficialNumber { get; set; }
    }
}
