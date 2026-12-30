using Application.DTOs.Request.EngineeringSupervision;

namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>عملية تعاقد. البنود والمعايير والعروض والوثائق والتنبيهات في التفاصيل فقط</summary>
    public class SupervisionTenderDto
    {
        public int Id { get; set; }
        public string Number { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        /// <summary>نطاق الأعمال في الإعلان</summary>
        public string? Scope { get; set; }
        public int Path { get; set; }
        public string PathName { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;

        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public int ProjectStatus { get; set; }
        public int BranchId { get; set; }

        public string RequestingParty { get; set; } = string.Empty;
        public string? Justification { get; set; }
        public string? BudgetLine { get; set; }
        public string? ReservationNumber { get; set; }
        public decimal? ReservedAmount { get; set; }
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
        /// <summary>لمن يملك رؤية الأسعار التقديرية وحده</summary>
        public decimal? EstimatedValue { get; set; }
        /// <summary>لمن يملك رؤيته أو تحديده وحده</summary>
        public decimal? SecretValue { get; set; }
        /// <summary>حُدّد السعر السري (يراه الجميع بلا رقمه)</summary>
        public bool HasSecretValue { get; set; }
        public int MaxDurationDays { get; set; }
        public decimal InitialGuaranteeAmount { get; set; }
        public int OfferValidityDays { get; set; }
        public SupervisionTermsDto Terms { get; set; } = new();
        public string? PaymentTerms { get; set; }
        public decimal DocsPassScore { get; set; }
        public decimal? TechnicalPassScore { get; set; }
        public decimal? TechnicalWeightPercent { get; set; }

        public string? AnnouncementNumber { get; set; }
        public DateTime? OpensAt { get; set; }
        public DateTime? ClosesAt { get; set; }
        public string? ReceivingPlace { get; set; }
        /// <summary>جهة الاستفسار في الإعلان</summary>
        public string? InquiryContact { get; set; }
        public string? ShortPeriodReason { get; set; }
        /// <summary>يبقى العارضون ملتزمين بعروضهم حتى هذا اليوم</summary>
        public DateTime? OffersValidUntil { get; set; }
        public DateTime? ObjectionEndsOn { get; set; }
        /// <summary>مهلة الفائز لاستكمال التعاقد</summary>
        public DateTime? AwardDeadline { get; set; }
        public string? ClosingReason { get; set; }
        /// <summary>تصنيف سبب الفشل أو الإلغاء للمؤشرات</summary>
        public int? ClosingCause { get; set; }
        public string? ClosingCauseName { get; set; }
        /// <summary>منذ متى هي في حالتها</summary>
        public DateTime StatusSince { get; set; }
        /// <summary>للمسودة: منذ متى هي مكتملة تنتظر الاعتماد؛ null = تنتظر من يكمّلها (أو أُعيدت إليه ولم يحفظ تعديلها)</summary>
        public DateTime? ReadyAt { get; set; }

        /// <summary>ترتيب الطرح (2 = أُعيد طرحها مرة)، والعملية التي أُعيد طرحها بهذه، والتي أعادت طرح هذه</summary>
        public int Attempt { get; set; }
        public int? PreviousTenderId { get; set; }
        public string? PreviousTenderNumber { get; set; }
        public int? NextTenderId { get; set; }
        public string? NextTenderNumber { get; set; }

        public int BidsCount { get; set; }
        /// <summary>عروض ما زالت تنافس (أو حُسمت بالترسية)</summary>
        public int ValidBidsCount { get; set; }
        public int PendingComplaintsCount { get; set; }
        public int AttachmentsCount { get; set; }
        /// <summary>الفائز وقيمة الترسية بعد اعتماد كتابها</summary>
        public string? WinnerName { get; set; }
        public decimal? AwardedValue { get; set; }
        /// <summary>العقد القائم الذي أُنشئ منها</summary>
        public int? ContractId { get; set; }
        public string? ContractNumber { get; set; }
        public int? ContractStatus { get; set; }
        public string? ContractStatusName { get; set; }

        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        /// <summary>يتغير مع كل تغيير في العروض والمحاضر أيضاً</summary>
        public byte[] RowVersion { get; set; } = [];

        // ==================== التفاصيل ====================
        public List<SupervisionTenderItemDto> Items { get; set; } = [];
        public List<SupervisionTenderCriterionDto> Criteria { get; set; } = [];
        /// <summary>بترتيب استلامها، ومعها رتبتها بعد إدخال الأسعار</summary>
        public List<SupervisionBidDto> Bids { get; set; } = [];
        /// <summary>محاضرها وكتب ترسيتها وإخطاراتها</summary>
        public List<SupervisionTenderPaperDto> Papers { get; set; } = [];
        public List<string> Warnings { get; set; } = [];
        /// <summary>ما ينقص المسودة لاعتمادها (null = مكتملة أو ليست مسودة)</summary>
        public string? ApprovalProblem { get; set; }
        /// <summary>أقل مدة للتقديم في إعدادات فرعها، وأقصر منها بقرار معلل؛ 0 للمسار المباشر، وnull في القائمة</summary>
        public int? MinAnnouncementDays { get; set; }

        // ==================== ما يستطيعه المستخدم الآن ====================
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public bool CanAttach { get; set; }
        public bool CanApprove { get; set; }
        public bool CanReturnToDraft { get; set; }
        public bool CanAnnounce { get; set; }
        public bool CanExtend { get; set; }
        public bool CanSetSecretValue { get; set; }
        public bool CanReceiveBids { get; set; }
        public bool CanStartOpening { get; set; }
        /// <summary>انتهت مهلة الاعتراض: يُفتح المالي</summary>
        public bool CanOpenFinancial { get; set; }
        /// <summary>المرحلة التي يُضاف محضر جلستها الآن (1 الوثائق، 2 الفني، 3 المالي)؛ null = لا شيء أو لا صلاحية</summary>
        public int? CanAddSession { get; set; }
        public bool CanAddAward { get; set; }
        public bool CanAddNotice { get; set; }
        public bool CanCreateContract { get; set; }
        public bool CanFail { get; set; }
        public bool CanCancel { get; set; }
        public bool CanRecordWinnerWithdrawal { get; set; }
        public bool CanRetender { get; set; }
        public bool CanAddComplaint { get; set; }
    }
}
