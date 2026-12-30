namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>طلب تعاقد (مسودة). ما تُرك فارغاً عند الإضافة من القيم الاختيارية يُؤخذ من إعدادات الفرع، وعند التعديل يبقى كما هو</summary>
    public class SupervisionTenderFormDto
    {
        /// <summary>عند الإضافة فقط</summary>
        public int ProjectId { get; set; }
        /// <summary>موضوع التعاقد، ويصير موضوع العقد</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>نطاق الأعمال كما يُكتب في الإعلان، ويصير نطاق العقد</summary>
        public string? Scope { get; set; }
        /// <summary>1 شراء مباشر أو تراضٍ، 2 مناقصة أو عروض أسعار بمغلفين، 3 متعدد المراحل بثلاثة مغلفات</summary>
        public int Path { get; set; }
        /// <summary>الجهة الطالبة</summary>
        public string RequestingParty { get; set; } = string.Empty;
        /// <summary>مبررات الاحتياج، وسند المسار 1 (يلزم لاعتماده)</summary>
        public string? Justification { get; set; }
        /// <summary>يلزمان لاعتماد المسارين 2 و3</summary>
        public string? BudgetLine { get; set; }
        public string? ReservationNumber { get; set; }
        public decimal? ReservedAmount { get; set; }

        /// <summary>1 دولار، 2 ليرة سورية: عملة الإعلان والعروض والعقد</summary>
        public int Currency { get; set; }
        /// <summary>الكلفة التقديرية: يُهمل ممن لا يملك رؤية الأسعار التقديرية</summary>
        public decimal? EstimatedValue { get; set; }
        /// <summary>أقصى مدة تنفيذ بالأيام</summary>
        public int MaxDurationDays { get; set; }
        /// <summary>التأمين الأولي المطلوب مع كل عرض بعملة العملية؛ 0 = بلا تأمين</summary>
        public decimal InitialGuaranteeAmount { get; set; }
        /// <summary>التزام العارض بعرضه بالأيام</summary>
        public int? OfferValidityDays { get; set; }

        /// <summary>شروط العقد القادم المالية ومدده</summary>
        public SupervisionTermsDto? Terms { get; set; }
        public string? PaymentTerms { get; set; }
        /// <summary>جهة الاستفسار ورقمها في الإعلان (تُعدَّل عند الإعلان أيضاً)</summary>
        public string? InquiryContact { get; set; }

        /// <summary>حد نجاح الوثائق (المساران 2 و3)</summary>
        public decimal? DocsPassScore { get; set; }
        /// <summary>حد النجاح الفني ووزن العلامة الفنية % (المسار 3)</summary>
        public decimal? TechnicalPassScore { get; set; }
        public decimal? TechnicalWeightPercent { get; set; }

        /// <summary>البنود المطروحة من النسخة المعمول بها من جدول الكميات؛ فارغة = عرض بسعر إجمالي. null عند التعديل = بلا تغيير</summary>
        public List<SupervisionTenderItemFormDto>? Items { get; set; }
        /// <summary>null عند الإضافة = بطاقة التحليل الفني، وعند التعديل = بلا تغيير</summary>
        public List<SupervisionTenderCriterionFormDto>? Criteria { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
