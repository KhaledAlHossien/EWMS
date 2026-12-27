namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>مطابقة الأعمال المنفذة بالكشوف (PC_04_01). الكميات المعتمدة والأسعار يكتبها النظام من تقرير الكميات والعقد</summary>
    public class SupervisionPriceMatchFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>عقد انتهت أعماله وله بنود؛ لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        /// <summary>خانة الملاحظات</summary>
        public string? Summary { get; set; }
        /// <summary>
        /// تقرير الكميات المعتمد: حصر فعلي أو محضر حصر مؤرشف للعقد. null عند الإضافة = آخر حصر فعلي وإلا آخر محضر، وعند التعديل = بلا تغيير
        /// </summary>
        public int? QuantityReportId { get; set; }
        public int StatementsCount { get; set; }
        public string? FinalStatementNumber { get; set; }
        public DateTime? FinalStatementDate { get; set; }
        /// <summary>كميات الكشوف كاملة (بند غاب عنها = صفر في الكشوف)؛ null = بلا تغيير</summary>
        public List<SupervisionPriceMatchLineFormDto>? Lines { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
