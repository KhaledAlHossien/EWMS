namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>محضر حصر الكميات أو الحصر الفعلي (بحسب document.kind): رأس الوثيقة وتفاصيله</summary>
    public class SupervisionQuantityReportDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        public int? StageNumber { get; set; }
        public bool IsFinal { get; set; }
        public bool IsCumulative { get; set; }
        public DateTime PeriodFrom { get; set; }
        public DateTime PeriodTo { get; set; }
        /// <summary>المكتوبة في الورقة</summary>
        public decimal? ProgressPercent { get; set; }
        /// <summary>
        /// نسبة الإنجاز وقيمة المنفَّذ التراكميتان بعد هذا المحضر، محسوبتان من البنود وأسعار العقد. للمسودة: ما ستكونان عليه
        /// إن أُرشفت الآن (في التفاصيل فقط). null = بلا بنود
        /// </summary>
        public decimal? MeasuredPercent { get; set; }
        public decimal? ExecutedValue { get; set; }
        public int LinesCount { get; set; }
        /// <summary>في التفاصيل فقط</summary>
        public List<SupervisionQuantityLineDto> Lines { get; set; } = [];
    }
}
