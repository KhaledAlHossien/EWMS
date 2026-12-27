namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>محضر استلام مؤقت (PC_01_02) أو نهائي (PC_06_02)</summary>
    public class SupervisionAcceptanceFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>45 مؤقت، 48 نهائي؛ لا يتغير بعد الإضافة</summary>
        public int Kind { get; set; }
        /// <summary>عقد انتهت أعماله (للمؤقت) أو استُلم مؤقتاً (للنهائي)؛ لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        public string? Summary { get; set; }
        /// <summary>قرار تشكيل لجنته. null عند الإضافة = آخر قرار للعقد، وعند التعديل = بلا تغيير</summary>
        public int? CommitteeDocumentId { get; set; }
        /// <summary>يوم كشف اللجنة</summary>
        public DateTime InspectionDate { get; set; }
        /// <summary>1 مقبول، 2 مقبول بملاحظات، 3 مرفوض</summary>
        public int Result { get; set; }
        /// <summary>ملاحظات اللجنة وقرارها؛ تلزم مع 2 و3</summary>
        public string? CommitteeNotes { get; set; }

        /// <summary>للمؤقت: فترة الضمان؛ null = من يوم الكشف ولمدة الضمان في العقد</summary>
        public DateTime? WarrantyStart { get; set; }
        public DateTime? WarrantyEnd { get; set; }
        /// <summary>للمؤقت: من يوقّعه على الورق</summary>
        public string? ContractorSignerName { get; set; }
        public string? OwnerDelegateName { get; set; }
        /// <summary>للنهائي: كتاب مطالبة المقاول</summary>
        public string? ClaimNumber { get; set; }
        public DateTime? ClaimDate { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
