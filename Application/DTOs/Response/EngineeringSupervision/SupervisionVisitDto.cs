namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>زيارة ميدانية: رأس الوثيقة (وفيه من خرج) وموعدها ونتائجها</summary>
    public class SupervisionVisitDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();

        public int VisitType { get; set; }
        public string VisitTypeName { get; set; } = string.Empty;
        public DateTime PlannedAt { get; set; }
        public DateTime? VisitedAt { get; set; }
        /// <summary>متى أُدخلت النتائج أول مرة ومن أدخلها (قد تتأخر عن الزيارة نفسها)</summary>
        public DateTime? EnteredAt { get; set; }
        public string? EnteredByName { get; set; }
        /// <summary>1 مخططة، 2 تنتظر النتائج، 3 تنتظر الأرشفة، 4 مؤرشفة، 5 ملغاة</summary>
        public int State { get; set; }
        public string StateName { get; set; } = string.Empty;
        /// <summary>مضت مهلة إدخال النتائج (من الإعدادات) ولم تُدخل</summary>
        public bool ResultsOverdue { get; set; }

        public string? ContractorRepresentative { get; set; }
        public string? SiteEngineer { get; set; }
        public string? WorksInProgress { get; set; }
        public decimal? WorkProgressPercent { get; set; }
        public string? Recommendations { get; set; }
        public string? ReferredTo { get; set; }
        public DateTime? NextVisitDate { get; set; }

        /// <summary>فحوص غير مطابقة، وملاحظات فُتحت فيها، وملاحظات سابقة أغلقتها</summary>
        public int NonConformingCount { get; set; }
        public int FindingsCount { get; set; }
        public int ClosedFindingsCount { get; set; }

        // ما يلي في التفاصيل فقط
        /// <summary>آخر زيارة للعقد قبلها</summary>
        public DateTime? PreviousVisitAt { get; set; }
        public List<SupervisionVisitCheckDto> Checks { get; set; } = [];
        /// <summary>ملاحظات فُتحت في هذه الزيارة</summary>
        public List<SupervisionFindingDto> Findings { get; set; } = [];
        /// <summary>ما تابعته هذه الزيارة من ملاحظات سابقة</summary>
        public List<SupervisionFindingFollowUpDto> FollowUps { get; set; } = [];
        /// <summary>ملاحظات العقد المفتوحة التي لم تتابعها هذه الزيارة (تُعرض في نموذج النتائج للمتابعة)</summary>
        public List<SupervisionFindingDto> PendingFindings { get; set; } = [];

        /// <summary>إدخال النتائج وتعديلها: من يعدّل الزيارات، أو من خرج إليها وله إدخال نتائج زياراته</summary>
        public bool CanEnterResults { get; set; }
        /// <summary>إلغاء زيارة لم تتم</summary>
        public bool CanCancel { get; set; }
    }
}
