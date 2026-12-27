using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// ملاحظة ميدانية بمرجع ثابت داخل عقدها: تفتحها زيارة، وتتابعها الزيارات التالية، ولا تُغلق إلا بدليل. تتبع العقد لا
    /// الزيارة لأنها تعيش عبر زيارات كثيرة.
    /// </summary>
    public class SupervisionFinding
    {
        public int Id { get; set; }

        public int ContractId { get; set; }
        public SupervisionContract Contract { get; set; } = null!;

        /// <summary>المرجع: 1، 2، 3… داخل العقد</summary>
        public int RefNumber { get; set; }
        public int OpenedInDocumentId { get; set; }
        public SupervisionDocument OpenedIn { get; set; } = null!;
        public int? ContractItemId { get; set; }
        public SupervisionContractItem? ContractItem { get; set; }

        /// <summary>التحدي أو الملاحظة</summary>
        public string Description { get; set; } = string.Empty;
        public string? Location { get; set; }
        public SupervisionFindingPriority Priority { get; set; }
        /// <summary>الإجراء التصحيحي المطلوب</summary>
        public string? CorrectiveAction { get; set; }
        /// <summary>المسؤول أو القسم</summary>
        public string? ResponsibleParty { get; set; }
        /// <summary>موعد المعالجة المكتوب عند فتحها</summary>
        public DateTime? FirstDueDate { get; set; }

        // ما يلي يُحسب من المتابعات عند كل حفظ (SupervisionFindingRules.Refresh)، ومحفوظ لأن القوائم والتنبيه الدوري تبحث به
        /// <summary>الموعد المعمول به: آخر موعد حددته متابعة، وإلا الموعد الأول</summary>
        public DateTime? DueDate { get; set; }
        public SupervisionFindingStatus Status { get; set; }
        /// <summary>الوثيقة التي تحققت من إغلاقها (إلزامية للمغلقة — قيد CHECK)</summary>
        public int? ClosedInDocumentId { get; set; }
        public SupervisionDocument? ClosedIn { get; set; }
        /// <summary>تنبيه تجاوز موعد المعالجة (يُمسح إن تغيّر الموعد)</summary>
        public DateTime? OverdueNotifiedAt { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<SupervisionFindingFollowUp> FollowUps { get; set; } = [];
    }
}
