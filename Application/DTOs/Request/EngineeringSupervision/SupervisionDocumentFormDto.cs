namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>وثيقة برأسها فقط: قرار لجنة، استلام موقع، أمر مباشرة، انتهاء أعمال، أو ورقة للأرشيف</summary>
    public class SupervisionDocumentFormDto : ISupervisionDocumentForm
    {
        /// <summary>النوع وما تخصه الوثيقة لا يتغير بعد الإضافة (يُهمل في التعديل). المشروع لكل الأنواع عدا 60 و61 و64</summary>
        public int ProjectId { get; set; }
        /// <summary>1 لجنة التنفيذ، 2 استلام الموقع من المالك، 3 تسليم الموقع وأمر المباشرة، 8 انتهاء الأعمال، 9 دفتر المساحة، 10 تقرير يومي، 11 محضر اجتماع، 12 كتاب أو وثيقة أخرى، 40 لجنة الاستلام المؤقت، 47 لجنة الاستلام النهائي، 60 لجنة الفض الفنية، 61 لجنة الفض المالية، 64 إخطار بالترسية</summary>
        public int Kind { get; set; }
        /// <summary>إلزامي للأنواع 3 و8 و40 و47، واختياري لغيرها (وثيقة تخص المشروع كله)</summary>
        public int? ContractId { get; set; }
        /// <summary>عملية التعاقد: للنوع 64</summary>
        public int? TenderId { get; set; }
        /// <summary>فرع الإشراف: للنوعين 60 و61 ولنظرة المؤسسة فقط؛ غيرها فرعه</summary>
        public int? BranchId { get; set; }
        /// <summary>1 من الإدارة، 2 وارد من الفرع التنفيذي (قرارا لجنتي الاستلام من الإدارة دائماً)</summary>
        public int Source { get; set; }
        /// <summary>الرقم المكتوب على الورقة</summary>
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        /// <summary>المباشرة المعتمدة (النوع 3)، أو انتهاء الأعمال الفعلي (النوع 8)</summary>
        public DateTime? EffectiveDate { get; set; }
        /// <summary>تاريخ تسليم الموقع: إلزامي للنوع 2، واختياري للنوع 3</summary>
        public DateTime? SiteHandoverDate { get; set; }
        /// <summary>آخر يوم تعمل فيه لجنة الفض (60 و61؛ فارغ = من إعدادات الفرع)، أو مهلة الفائز لاستكمال التعاقد (64، إلزامي)</summary>
        public DateTime? ValidUntil { get; set; }
        /// <summary>الملاحظات، أو ملخص الورقة (إلزامي للأنواع 9–12)</summary>
        public string? Summary { get; set; }
        /// <summary>من وقّع الورقة بترتيبهم؛ null في التعديل = بلا تغيير. يُهمل لما يُوقَّع إلكترونياً</summary>
        public List<SupervisionPersonFormDto>? People { get; set; }
        /// <summary>أعضاء اللجنة: للأنواع 1 و40 و47 و60 و61 (وأعضاء لجنتي الاستلام والفض هم من يوقّع محاضرهما، عدا منظم الجلسات)</summary>
        public List<SupervisionCommitteeMemberFormDto>? Members { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
