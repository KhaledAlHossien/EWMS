namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>تقرير لجنة الجودة (PC_02_02): رأس الوثيقة (وفيه لجنتها وتواقيعها) وكشفها</summary>
    public class SupervisionQualityReportDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        /// <summary>الزيارة الميدانية للجنة</summary>
        public DateTime VisitedAt { get; set; }
        /// <summary>المراجع التي جرى التحقق منها (1، 2، 4، 8)</summary>
        public List<int> CheckedReferences { get; set; } = [];
        public string? Recommendations { get; set; }
        // الفحوص بحسب تقييمها
        public int ConformingCount { get; set; }
        public int ConformingWithNotesCount { get; set; }
        public int NonConformingCount { get; set; }
        public int SevereCount { get; set; }
        /// <summary>ملاحظات فتحها التقرير، وملاحظات سابقة أغلقها</summary>
        public int FindingsCount { get; set; }
        public int ClosedFindingsCount { get; set; }

        // ما يلي في التفاصيل فقط
        public List<SupervisionVisitCheckDto> Checks { get; set; } = [];
        public List<SupervisionFindingDto> Findings { get; set; } = [];
        public List<SupervisionFindingFollowUpDto> FollowUps { get; set; } = [];
        /// <summary>ملاحظات العقد المفتوحة التي لم يتابعها التقرير (للمسودة)</summary>
        public List<SupervisionFindingDto> PendingFindings { get; set; } = [];
    }
}
