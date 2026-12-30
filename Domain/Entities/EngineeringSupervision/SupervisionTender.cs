using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// عملية تعاقد لمشروع: من الطلب إلى الترسية بمساراتها الثلاثة، وتنتهي بعقد أو بفشل أو إلغاء. شروطها تُنسخ من إعدادات الفرع
    /// ثم تصير شروط الإعلان، ومنها تُنسخ إلى العقد. ما أُعلن لا يتغير: التعديل للمسودة وحدها.
    /// </summary>
    public class SupervisionTender : ISupervisionTerms, ISupervisionStatusDated
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public SupervisionProject Project { get; set; } = null!;

        /// <summary>رقم النظام: TN-26-0001</summary>
        public string Number { get; set; } = string.Empty;
        /// <summary>موضوع التعاقد (ويصير موضوع العقد)</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>نطاق الأعمال كما يُكتب في الإعلان (ويصير نطاق العقد)</summary>
        public string? Scope { get; set; }
        public SupervisionTenderPath Path { get; set; }
        public SupervisionTenderStatus Status { get; set; }
        /// <summary>منذ متى هي في حالتها (يكتبه المستودع)</summary>
        public DateTime StatusSince { get; set; }
        /// <summary>منذ متى اكتملت المسودة فصارت بانتظار الاعتماد؛ فارغ = تنتظر من يكمّلها. إعادتها إلى مسودة تمسحه حتى يُحفظ تعديلها</summary>
        public DateTime? ReadyAt { get; set; }

        /// <summary>الجهة الطالبة</summary>
        public string RequestingParty { get; set; } = string.Empty;
        /// <summary>مبررات الاحتياج؛ وللمباشر والتراضي سنده (احتكار، طارئ، فشل المناقصة…)</summary>
        public string? Justification { get; set; }
        /// <summary>بند الموازنة وحجز الاعتماد: لا إعلان بدونهما</summary>
        public string? BudgetLine { get; set; }
        public string? ReservationNumber { get; set; }
        public decimal? ReservedAmount { get; set; }

        public SupervisionCurrency Currency { get; set; }
        /// <summary>الكلفة التقديرية (بصلاحية عرض الأسعار التقديرية)</summary>
        public decimal? EstimatedValue { get; set; }
        /// <summary>السعر السري من قسم التسعير (بصلاحيته وحدها)؛ يُثبَّت قبل إدخال أول سعر</summary>
        public decimal? SecretValue { get; set; }

        /// <summary>أقصى مدة تنفيذ يقبلها الإعلان بالأيام</summary>
        public int MaxDurationDays { get; set; }
        /// <summary>التأمين الأولي المطلوب مع كل عرض؛ 0 = بلا تأمين</summary>
        public decimal InitialGuaranteeAmount { get; set; }
        /// <summary>كم يوماً يبقى العارض ملتزماً بعرضه بعد انتهاء التقديم</summary>
        public int OfferValidityDays { get; set; }

        public decimal DailyPenaltyPercent { get; set; }
        public int? PenaltyDoublesEveryDays { get; set; }
        public decimal PenaltyCapPercent { get; set; }
        public int? MaxDelayDays { get; set; }
        public decimal FinalGuaranteePercent { get; set; }
        public decimal RetentionPercent { get; set; }
        public decimal ChangeLimitPercent { get; set; }
        public int WarrantyMonths { get; set; }
        public string? PaymentTerms { get; set; }

        /// <summary>حد نجاح الوثائق من مجموع معاييرها (المساران 2 و3)</summary>
        public decimal DocsPassScore { get; set; }
        /// <summary>حد النجاح الفني من مجموع معاييره، ووزن العلامة الفنية في التنسيب (المسار 3 وحده)</summary>
        public decimal? TechnicalPassScore { get; set; }
        public decimal? TechnicalWeightPercent { get; set; }

        public string? AnnouncementNumber { get; set; }
        /// <summary>بداية التقديم ونهايته (بالساعة)</summary>
        public DateTime? OpensAt { get; set; }
        public DateTime? ClosesAt { get; set; }
        public string? ReceivingPlace { get; set; }
        /// <summary>جهة الاستفسار ورقمها في الإعلان</summary>
        public string? InquiryContact { get; set; }
        /// <summary>القرار المعلل بإعلان أقصر من المدة في الإعدادات</summary>
        public string? ShortPeriodReason { get; set; }

        /// <summary>آخر يوم للاعتراض على النتائج الفنية (إن فُعّلت المهلة)</summary>
        public DateTime? ObjectionEndsOn { get; set; }
        /// <summary>مهلة الفائز لاستكمال التعاقد: تكتبها أرشفة إخطار الترسية</summary>
        public DateTime? AwardDeadline { get; set; }

        /// <summary>العملية الفاشلة أو الملغاة التي أُعيد طرحها بهذه، وترتيب المحاولة (1 = الأولى)</summary>
        public int? PreviousTenderId { get; set; }
        public SupervisionTender? PreviousTender { get; set; }
        public int Attempt { get; set; } = 1;
        /// <summary>سبب الفشل أو الإلغاء (إلزامي معهما — قيد CHECK)</summary>
        public string? ClosingReason { get; set; }
        public SupervisionTenderClosingCause? ClosingCause { get; set; }

        /// <summary>
        /// تنبيهات العامل، مرة لكل منها: لا لجنة سارية والاستلام ينتهي قريباً، انتهى الاستلام ولم يبدأ الفض، اقتربت مهلة الفائز ولم
        /// يُوقَّع العقد، مضت المهلة
        /// </summary>
        public DateTime? CommitteeAlertAt { get; set; }
        public DateTime? OpeningAlertAt { get; set; }
        public DateTime? SigningAlertAt { get; set; }
        public DateTime? DeadlineAlertAt { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        /// <summary>يُكتب مع كل تغيير في عروضها ومحاضرها أيضاً، فيكون RowVersion رمز تزامن العملية كلها</summary>
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<SupervisionTenderItem> Items { get; set; } = [];
        public List<SupervisionTenderCriterion> Criteria { get; set; } = [];
        public List<SupervisionBid> Bids { get; set; } = [];
    }
}
