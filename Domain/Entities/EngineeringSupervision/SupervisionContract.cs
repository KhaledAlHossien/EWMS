using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// عقد مع مقاول — محور الإشراف: للمشروع عقد أو أكثر (كهرباء وحدها، مصاعد وحدها…)، ولكل عقد شروطه المالية وبنوده وكفالاته.
    /// القيمة والمدة الأصليتان لا تتغيران بعد التوقيع: أثر أوامر التغيير المؤرشفة في حقوله، وما يُحسب عليه العقد هو CurrentValue
    /// و CurrentDurationDays.
    /// </summary>
    public class SupervisionContract : ISupervisionTerms, ISupervisionStatusDated
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public SupervisionProject Project { get; set; } = null!;

        public int ContractorId { get; set; }
        public SupervisionContractor Contractor { get; set; } = null!;

        /// <summary>عملية التعاقد التي رست عليه (عقد واحد سارٍ لكل عملية)؛ فارغ = عقد أُضيف مباشرة</summary>
        public int? TenderId { get; set; }
        public SupervisionTender? Tender { get; set; }

        /// <summary>رقم العقد الرسمي — فريد، ويلزم عند التوقيع</summary>
        public string? Number { get; set; }
        /// <summary>موضوع العقد</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>نطاق العمل</summary>
        public string? Scope { get; set; }
        public SupervisionContractStatus Status { get; set; }
        /// <summary>منذ متى هو في حالته (يكتبه المستودع)؛ والتواريخ الورقية في حقولها</summary>
        public DateTime StatusSince { get; set; }

        public SupervisionCurrency Currency { get; set; }
        /// <summary>سعر الصرف المعتمد (ليرة لكل دولار)</summary>
        public decimal? UsdToSypRate { get; set; }
        /// <summary>القيمة الأصلية</summary>
        public decimal Value { get; set; }

        /// <summary>تاريخ التوقيع</summary>
        public DateTime? ContractDate { get; set; }
        /// <summary>تاريخ التصديق</summary>
        public DateTime? CertifiedDate { get; set; }
        /// <summary>المدة العقدية بالأيام</summary>
        public int DurationDays { get; set; }
        /// <summary>المباشرة: تكتبه أرشفة أمر المباشرة</summary>
        public DateTime? CommencementDate { get; set; }
        /// <summary>الانتهاء الفعلي: تكتبه أرشفة كتاب انتهاء الأعمال</summary>
        public DateTime? ActualEndDate { get; set; }
        /// <summary>الضمان: يبدأ بمحضر الاستلام المؤقت (المرحلة 3)</summary>
        public DateTime? WarrantyStart { get; set; }
        public DateTime? WarrantyEnd { get; set; }

        public decimal DailyPenaltyPercent { get; set; }
        public int? PenaltyDoublesEveryDays { get; set; }
        public decimal PenaltyCapPercent { get; set; }
        public int? MaxDelayDays { get; set; }
        public decimal FinalGuaranteePercent { get; set; }
        public decimal RetentionPercent { get; set; }
        public decimal ChangeLimitPercent { get; set; }
        public int WarrantyMonths { get; set; }
        public string? PaymentTerms { get; set; }

        /// <summary>أثر أوامر التغيير المؤرشفة: مجموع قيمها (±)، وأيام التمديد (±)، والأيام المبررة. تكتبه أرشفة الأمر وإعادته مسودة</summary>
        public decimal ChangesValue { get; set; }
        public int ExtensionDays { get; set; }
        public int JustifiedDays { get; set; }
        /// <summary>
        /// ما يُقارن بحد أوامر التغيير، كلٌّ وحده: قيمة ما زاد على الأصل وقيمة ما نقص عنه. بند زاد في أمر ونقص في آخر يُحسب صافيه
        /// </summary>
        public decimal ChangeIncreases { get; set; }
        public decimal ChangeDecreases { get; set; }

        /// <summary>القيمة والمدة بعد أوامر التغيير (في الذاكرة؛ والاستعلام يجمع حقليها)</summary>
        public decimal CurrentValue => Value + ChangesValue;
        public int CurrentDurationDays => DurationDays + ExtensionDays;

        /// <summary>آخر تنبيه مدة أُرسل: 25، 50، 75، 99 اقتربت نهايتها، 100 انتهت، 101 بلغت غرامة تأخيره سقفها (SupervisionRules.TimeAlert)</summary>
        public int? TimeAlertPercent { get; set; }
        /// <summary>آخر تنبيه بموعد خطوته (توقيع، تصديق، أمر مباشرة، بدء العمل)؛ ما سبق StatusSince كان لخطوة قبلها</summary>
        public DateTime? StepAlertAt { get; set; }
        /// <summary>متى بلغ المنفَّذ 80% من الكميات (ونُبّه عنه)</summary>
        public DateTime? QuantityAlertAt { get; set; }
        /// <summary>تنبيه قرب نهاية الضمان — المرحلة 3</summary>
        public DateTime? WarrantyAlertAt { get; set; }

        /// <summary>سبب الفسخ أو الإلغاء (إلزامي معهما — قيد CHECK)</summary>
        public string? ClosingReason { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<SupervisionContractItem> Items { get; set; } = [];
        public List<SupervisionGuarantee> Guarantees { get; set; } = [];
        /// <summary>بطاقة التحقق قبل التوقيع</summary>
        public List<SupervisionChecklistAnswer> Answers { get; set; } = [];
    }
}
