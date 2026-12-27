namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>تقرير مطابقة مواد المستودع (P_05): ما سحبه المقاول من مستودعات الإدارة مقابل ما نفّذه وأعاده</summary>
    public class SupervisionMaterialReport
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>المستودع</summary>
        public string? WarehouseName { get; set; }
        /// <summary>مستلم المواد وتاريخ استلامها</summary>
        public string? ReceivedByName { get; set; }
        public DateTime? ReceivedDate { get; set; }
        /// <summary>تقرير إجمالي المواد المسحوبة من المستودع</summary>
        public string? WithdrawalReportNumber { get; set; }
        public DateTime? WithdrawalReportDate { get; set; }
        /// <summary>تقرير لجنة رقابة المستودع</summary>
        public string? ControlReportNumber { get; set; }
        public DateTime? ControlReportDate { get; set; }
        /// <summary>تقرير الكميات المنفذة المعتمد</summary>
        public int? QuantityReportId { get; set; }
        public SupervisionQuantityReport? QuantityReport { get; set; }

        public List<SupervisionMaterialLine> Lines { get; set; } = [];
    }
}
