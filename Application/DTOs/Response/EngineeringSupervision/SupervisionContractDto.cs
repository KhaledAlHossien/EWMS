using Application.DTOs.Request.EngineeringSupervision;

namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionContractDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public int ProjectStatus { get; set; }
        public int BranchId { get; set; }

        public int ContractorId { get; set; }
        public string ContractorName { get; set; } = string.Empty;
        public string? ContractorCompany { get; set; }
        /// <summary>عملية التعاقد التي أُنشئ من ترسيتها (مقاوله منها فلا يتغير)؛ null = أُضيف مباشرة</summary>
        public int? TenderId { get; set; }
        public string? TenderNumber { get; set; }

        public string? Number { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Scope { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        /// <summary>منذ متى هو في حالته</summary>
        public DateTime StatusSince { get; set; }
        /// <summary>سبب الفسخ أو الإلغاء</summary>
        public string? ClosingReason { get; set; }

        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
        public decimal? UsdToSypRate { get; set; }
        /// <summary>القيمة الأصلية؛ لا تغيّرها أوامر التغيير</summary>
        public decimal Value { get; set; }
        /// <summary>صافي أوامر التغيير المعتمدة (±)، والقيمة بعدها</summary>
        public decimal ChangesValue { get; set; }
        public decimal CurrentValue => Value + ChangesValue;
        /// <summary>ما بلغته الزيادات والنواقص من حد أوامر التغيير، كلٌّ وحدها</summary>
        public SupervisionChangeLimitDto ChangeLimit { get; set; } = new();

        public DateTime? ContractDate { get; set; }
        public DateTime? CertifiedDate { get; set; }
        /// <summary>المدة الأصلية، وما مدّدته أوامر التغيير المعتمدة (±)، والمدة بعدها</summary>
        public int DurationDays { get; set; }
        public int ExtensionDays { get; set; }
        public int CurrentDurationDays => DurationDays + ExtensionDays;
        /// <summary>أيام مبررة من أوامر التغيير: لا تمدّد العقد، وتُطرح من أيام غرامة التأخير</summary>
        public int JustifiedDays { get; set; }
        /// <summary>من أمر المباشرة وكتاب انتهاء الأعمال المؤرشفين؛ plannedEndDate = المباشرة + المدة بعد التغيير</summary>
        public DateTime? CommencementDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        /// <summary>الإنجاز التعاقدي بالمدة الأصلية</summary>
        public DateTime? OriginalEndDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        public DateTime? WarrantyStart { get; set; }
        public DateTime? WarrantyEnd { get; set; }

        public SupervisionTermsDto Terms { get; set; } = new();
        public string? PaymentTerms { get; set; }

        public int ItemsCount { get; set; }
        /// <summary>مجموع الكمية بعد التغيير × السعر للبنود؛ null = عقد بقيمة إجمالية بلا بنود</summary>
        public decimal? ItemsTotal { get; set; }
        public int GuaranteesCount { get; set; }
        /// <summary>مرفقات العقد نفسه (لا مرفقات كفالاته)</summary>
        public int AttachmentsCount { get; set; }
        /// <summary>وثائق العقد بكل أنواعها، ومنها ما لم يُؤرشف بعد (مسودة أو تنتظر التواقيع أو مرفوضة)</summary>
        public int DocumentsCount { get; set; }
        public int DraftDocumentsCount { get; set; }
        /// <summary>التأمين النهائي المطلوب من قيمة العقد بعد التغيير (0 مع الإعفاء)، والمحجوز منه بعملة العقد</summary>
        public decimal FinalGuaranteeRequired { get; set; }
        public decimal FinalGuaranteeHeld { get; set; }
        /// <summary>سُجّل له إعفاء من التأمين النهائي (جهات القطاع العام)</summary>
        public bool FinalGuaranteeExempt { get; set; }

        public SupervisionContractFollowUpDto FollowUp { get; set; } = new();

        /// <summary>
        /// تنبيهات لا تمنع: مقاول موقوف بعد التعاقد، وثائق منتهية، قيمة لا تطابق البنود، تأمين ناقص، تأخير، تجاوز الكميات، ملاحظات
        /// متأخرة — في التفاصيل فقط
        /// </summary>
        public List<string> Warnings { get; set; } = [];

        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        /// <summary>في التفاصيل فقط</summary>
        public List<SupervisionContractItemDto> Items { get; set; } = [];

        public bool CanEdit { get; set; }
        /// <summary>إضافة مرفقات العقد: بعد التوقيع والفسخ أيضاً ما دام المشروع مفتوحاً</summary>
        public bool CanAttach { get; set; }
        public bool CanDelete { get; set; }
        public bool CanSign { get; set; }
        public bool CanCertify { get; set; }
        public bool CanReturnToPreparation { get; set; }
        public bool CanCancel { get; set; }
        public bool CanTerminate { get; set; }
        public bool CanAddGuarantee { get; set; }
        /// <summary>عقد بالدولار: كتابة سعر الصرف أو تعديله (ExchangeRate)، قبل التوقيع وبعده</summary>
        public bool CanSetExchangeRate { get; set; }

        /// <summary>ما أستطيع إضافته إلى العقد في مرحلته الآن (وثائق الاستلام بأسباب منعها في SupervisionAcceptances/Progress)</summary>
        public bool CanAddDocument { get; set; }
        /// <summary>أنواع SupervisionDocuments/Create المقبولة لهذا العقد الآن؛ فارغة = canAddDocument لا</summary>
        public List<int> AddableDocumentKinds { get; set; } = [];
        public bool CanAddVisit { get; set; }
        /// <summary>محضر حصر كميات (النوع 5)</summary>
        public bool CanAddQuantityReport { get; set; }
        /// <summary>مطابقة مواد دورية (النوع 7)</summary>
        public bool CanAddMaterialReport { get; set; }
        /// <summary>أمر تغيير (النوع 20)؛ ولعقد مفسوخ بأيام مبررة وحدها</summary>
        public bool CanAddChange { get; set; }
        /// <summary>إنذار مقاول (النوع 22)</summary>
        public bool CanAddWarning { get; set; }
        /// <summary>إنذارات يقترحها النظام، لمن يملك إضافتها — في التفاصيل فقط</summary>
        public List<SupervisionWarningSuggestionDto> SuggestedWarnings { get; set; } = [];
    }
}
