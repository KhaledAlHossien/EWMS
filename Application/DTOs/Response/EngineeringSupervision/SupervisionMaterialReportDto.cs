namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>تقرير مطابقة مواد المستودع الدوري أو مطابقة الاستلام (بحسب document.kind): رأس الوثيقة وتفاصيله</summary>
    public class SupervisionMaterialReportDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        public string? WarehouseName { get; set; }
        public string? ReceivedByName { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public string? WithdrawalReportNumber { get; set; }
        public DateTime? WithdrawalReportDate { get; set; }
        public string? ControlReportNumber { get; set; }
        public DateTime? ControlReportDate { get; set; }
        public int? QuantityReportId { get; set; }
        public string? QuantityReportNumber { get; set; }
        public DateTime? QuantityReportDate { get; set; }
        /// <summary>كتاب انتهاء أعمال العقد إن أُرشف (رقم ورقته وإلا رقم النظام)</summary>
        public string? EndOfWorksNumber { get; set; }
        public DateTime? EndOfWorksDate { get; set; }

        public int LinesCount { get; set; }
        /// <summary>مواد فيها فرق، ومجموع قيمة الفروق بأسعارها</summary>
        public int DifferencesCount { get; set; }
        public decimal DifferencesValue { get; set; }
        /// <summary>في التفاصيل فقط</summary>
        public List<SupervisionMaterialLineDto> Lines { get; set; } = [];
    }
}
