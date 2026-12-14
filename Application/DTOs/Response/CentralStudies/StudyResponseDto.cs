namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>إشعار الرد على التكليف</summary>
    public class StudyResponseDto : StudyDocumentDtoBase
    {
        public int Id { get; set; }
        public int AssignmentId { get; set; }
        public string AssignmentNumber { get; set; } = string.Empty;
        public string? ProjectCode { get; set; }
        public int RequestId { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int FollowingDepartmentId { get; set; }
        public string FollowingDepartmentName { get; set; } = string.Empty;
        public DateTime ResponseDate { get; set; }
        public int? ProposedManagerUserId { get; set; }
        /// <summary>اسم الموظف، أو الاسم من خارج النظام حين لا موظف</summary>
        public string? ProposedManagerName { get; set; }
        public string? ProposedExternalManagerName { get; set; }
        public int Recommendation { get; set; }
        public string RecommendationName { get; set; } = string.Empty;
        public int? RequiredDays { get; set; }
        /// <summary>المدة اللازمة لإعداد الدراسة بتقدير مكتب التخطيط (أيام)</summary>
        public int? PlanningOfficeDays { get; set; }
        public string ResponseNumber { get; set; } = string.Empty;
        public decimal? SiteArea { get; set; }
        public string? SiteNote { get; set; }
        /// <summary>التكلفة المبدئية المدخلة يدوياً (جزء القسم المتابع)</summary>
        public decimal? InitialCost { get; set; }
        public bool CostsInUsd { get; set; }
        public decimal? UsdToSypRate { get; set; }
        /// <summary>مجموع جدول التكلفة التفصيلي (يُحسب)</summary>
        public decimal TotalCost { get; set; }
        /// <summary>يعدّل جزء القسم المتابع الآن (مسودة أو مرفوض، من قسم التكليف)</summary>
        public bool CanEditFollowingPart { get; set; }
        /// <summary>يعدّل جزء التخطيط الآن (وقع القسم المتابع وجاء دور التخطيط)</summary>
        public bool CanEditPlanningPart { get; set; }
        /// <summary>يضع مدة مكتب التخطيط الآن (نافذة جزء التخطيط نفسها، لحامل SetStudyPlanningOfficeDuration)</summary>
        public bool CanEditPlanningOfficeDays { get; set; }
        /// <summary>الناقص من جزء القسم المتابع قبل إرساله للاعتماد وتوقيعه (فارغة = مكتمل، ودائماً فارغة مع «غير متاح»)</summary>
        public List<string> FollowingPartMissing { get; set; } = [];
        /// <summary>الناقص من جزء التخطيط قبل توقيعه (فارغة = مكتمل، ودائماً فارغة مع «غير متاح»)</summary>
        public List<string> PlanningPartMissing { get; set; } = [];
        public List<ResponseBuildingDto> Buildings { get; set; } = [];
        public List<ResponseCostItemDto> CostItems { get; set; } = [];
        public List<ResponseStaffDto> StaffEstimates { get; set; } = [];
        public List<StudyItemDto> LogisticItems { get; set; } = [];
        /// <summary>الجهة المستفيدة من الطلب</summary>
        public string MainBeneficiary { get; set; } = string.Empty;
        public string? SubBeneficiary { get; set; }
        /// <summary>يُنشئ معاملة الديوان (رد معتمد بلا معاملة ولا أمر بدء)</summary>
        public bool CanCreateDiwanTransaction { get; set; }
        /// <summary>مرحلة معاملة الديوان إن وُجدت (لصفحة الرد: قيد تعديل تخطيطي أو فني بعد رفض مركزي)</summary>
        public int? DiwanStage { get; set; }
        public string? DiwanStageName { get; set; }
        /// <summary>أثناء التعديل التخطيطي أو الفني فقط: سبب التعديل كما كتبه مدير المشاريع</summary>
        public string? DiwanRevisionReason { get; set; }
        /// <summary>أثناء التعديل فقط: سبب الرفض المركزي كما كتبه رئيس الفرع</summary>
        public string? DiwanRejectionNote { get; set; }
    }
}
