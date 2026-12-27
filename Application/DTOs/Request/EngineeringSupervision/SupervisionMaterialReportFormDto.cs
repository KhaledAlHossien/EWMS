namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>تقرير مطابقة كميات مواد المستودع (P_05)، أو مطابقتها عند الاستلام (PC_04_02)</summary>
    public class SupervisionMaterialReportFormDto : ISupervisionDocumentForm
    {
        /// <summary>7 التقرير الدوري (الافتراضي)، 44 مطابقة الاستلام؛ لا يتغير بعد الإضافة</summary>
        public int? Kind { get; set; }
        /// <summary>عقد موقّع، ولمطابقة الاستلام عقد انتهت أعماله؛ لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        /// <summary>1 من الإدارة، 2 وارد من الفرع التنفيذي</summary>
        public int Source { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        public string? WarehouseName { get; set; }
        /// <summary>مستلم المواد وتاريخ الاستلام</summary>
        public string? ReceivedByName { get; set; }
        public DateTime? ReceivedDate { get; set; }
        /// <summary>تقرير إجمالي المواد المسحوبة من المستودع</summary>
        public string? WithdrawalReportNumber { get; set; }
        public DateTime? WithdrawalReportDate { get; set; }
        /// <summary>تقرير لجنة رقابة المستودع</summary>
        public string? ControlReportNumber { get; set; }
        public DateTime? ControlReportDate { get; set; }
        /// <summary>تقرير الكميات المنفذة المعتمد: محضر حصر أو حصر فعلي من العقد نفسه</summary>
        public int? QuantityReportId { get; set; }
        /// <summary>ملاحظات إضافية</summary>
        public string? Summary { get; set; }
        /// <summary>أسماء التقرير الورقي (لا تُحفظ لمطابقة الاستلام: تُوقَّع في النظام)</summary>
        public List<SupervisionPersonFormDto>? People { get; set; }
        /// <summary>المواد كاملة بترتيبها؛ null = بلا تغيير (أُدخلت من Excel)</summary>
        public List<SupervisionMaterialLineFormDto>? Lines { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
