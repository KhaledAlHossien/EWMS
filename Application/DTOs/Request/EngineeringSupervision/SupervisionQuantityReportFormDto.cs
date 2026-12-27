namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>محضر حصر الكميات (P_04)</summary>
    public class SupervisionQuantityReportFormDto : ISupervisionDocumentForm
    {
        /// <summary>عقد موقّع؛ لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        /// <summary>1 من الإدارة، 2 وارد من الفرع التنفيذي</summary>
        public int Source { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        /// <summary>رقم التقرير المرحلي كما في الورقة</summary>
        public int? StageNumber { get; set; }
        /// <summary>محضر نهائي لا مرحلي</summary>
        public bool IsFinal { get; set; }
        /// <summary>كمياته من بداية العقد؛ false = كميات الفترة وحدها وتُضاف إلى ما قبلها</summary>
        public bool IsCumulative { get; set; }
        public DateTime PeriodFrom { get; set; }
        public DateTime PeriodTo { get; set; }
        /// <summary>نسبة الإنجاز المكتوبة في الورقة (0–100)</summary>
        public decimal? ProgressPercent { get; set; }
        /// <summary>ملاحظات إضافية</summary>
        public string? Summary { get; set; }
        public List<SupervisionPersonFormDto>? People { get; set; }
        /// <summary>قائمة البنود كاملة: ما غاب عنها يُحذف؛ null = بلا تغيير (أُدخلت من Excel)</summary>
        public List<SupervisionQuantityLineFormDto>? Lines { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
