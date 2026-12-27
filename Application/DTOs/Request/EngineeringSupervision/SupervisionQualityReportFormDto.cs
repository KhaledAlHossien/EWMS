namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>
    /// تقرير لجنة الجودة (PC_02_02): كشفها وفحوصها وما فتحته أو تابعته من ملاحظات. القوائم كاملة: ما غاب عن القائمة يُحذف، وقائمة
    /// null = بلا تغيير.
    /// </summary>
    public class SupervisionQualityReportFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>عقد انتهت أعماله؛ لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        public string? PaperNumber { get; set; }
        /// <summary>تاريخ التقرير</summary>
        public DateTime DocumentDate { get; set; }
        public string? Summary { get; set; }
        /// <summary>تاريخ الزيارة الميدانية للجنة ووقتها</summary>
        public DateTime VisitedAt { get; set; }
        /// <summary>المراجع التي جرى التحقق منها: 1 العقد وملحقاته، 2 المخططات والمواصفات المعتمدة، 4 جدول الكميات، 8 اعتمادات المواد وعينات التنفيذ</summary>
        public List<int>? CheckedReferences { get; set; }
        public string? Recommendations { get; set; }
        /// <summary>أعضاء اللجنة برئيسها: يوقّعون التقرير</summary>
        public List<SupervisionCommitteeMemberFormDto>? Members { get; set; }
        /// <summary>البنود والعناصر المفحوصة؛ وبند غير مطابق يُربط بملاحظة فيها إجراؤه التصحيحي وموعد معالجته</summary>
        public List<SupervisionVisitCheckFormDto>? Checks { get; set; }
        public List<SupervisionVisitFindingFormDto>? Findings { get; set; }
        public List<SupervisionVisitFollowUpFormDto>? FollowUps { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
