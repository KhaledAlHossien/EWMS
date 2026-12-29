namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>معاملة تنتظر خطوة: عملية تعاقد، أو عقد لم يُباشَر، أو وثيقة تنتظر توقيعاً</summary>
    public class SupervisionWaitingDto
    {
        /// <summary>SupervisionEntityType: ‏10 عملية تعاقد، 2 عقد، 9 وثيقة — والمعرّف صفحته</summary>
        public int EntityType { get; set; }
        public int EntityId { get; set; }
        /// <summary>رقم العملية أو العقد أو الوثيقة (العقد قبل توقيعه قد يكون بلا رقم)</summary>
        public string? Number { get; set; }
        public string Title { get; set; } = string.Empty;

        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        /// <summary>فارغ لقراري لجنتي الفض</summary>
        public int? ProjectId { get; set; }
        public string? ProjectCode { get; set; }
        public string? ProjectName { get; set; }
        public int? TenderId { get; set; }
        public int? ContractId { get; set; }
        public string? ContractorName { get; set; }
        /// <summary>الوثيقة التي تقف المعاملة عندها (محضر، كتاب ترسية، إخطار…)</summary>
        public int? DocumentId { get; set; }
        public int? DocumentKind { get; set; }
        public string? DocumentKindName { get; set; }
        public string? DocumentNumber { get; set; }

        /// <summary>SupervisionWaitingStep</summary>
        public int Step { get; set; }
        public string StepName { get; set; } = string.Empty;
        public DateTime Since { get; set; }
        /// <summary>أيام الانتظار بالتقويم</summary>
        public int Days { get; set; }
        /// <summary>مهلة الخطوة من إعدادات الفرع</summary>
        public int TargetDays { get; set; }
        public bool IsLate { get; set; }
        /// <summary>من تنتظره (خمسة أسماء على الأكثر)؛ قائمة فارغة = لا أحد في الفرع يملك صلاحية هذه الخطوة</summary>
        public List<SupervisionResponsibleDto> Responsible { get; set; } = [];
        public int ResponsibleTotal { get; set; }
    }
}
