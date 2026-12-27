namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>
    /// متابعة تنفيذ العقد من وثائقه. المدة لكل من يرى العقد؛ والإنجاز المقيس وقيمته لمن يرى محاضر الحصر؛ والزيارات والملاحظات لمن
    /// يرى الزيارات (وإلا null).
    /// </summary>
    public class SupervisionContractFollowUpDto
    {
        /// <summary>المنقضي من المدة: 100 = يوم الإنجاز التعاقدي، وأكثر = تجاوزه. يتوقف عند الانتهاء الفعلي؛ null قبل المباشرة</summary>
        public int? ElapsedPercent { get; set; }
        /// <summary>الباقي حتى الإنجاز التعاقدي لعقد قيد التنفيذ؛ null لغيره ولمن تجاوز مدته</summary>
        public int? DaysLeft { get; set; }
        /// <summary>التأخير عن الإنجاز التعاقدي: حتى اليوم لعقد قيد التنفيذ، وحتى الانتهاء الفعلي بعده</summary>
        public int DelayDays { get; set; }

        /// <summary>النسبة المعروضة: المقيسة إن وُجدت، وإلا التقديرية</summary>
        public decimal? ProgressPercent { get; set; }
        public bool ProgressIsMeasured { get; set; }
        /// <summary>من بنود محاضر الحصر المؤرشفة وأسعار العقد، حتى نهاية فترة آخرها</summary>
        public decimal? MeasuredPercent { get; set; }
        public DateTime? MeasuredAt { get; set; }
        /// <summary>قيمة المنفَّذ حتى ذلك التاريخ بعملة العقد</summary>
        public decimal? ExecutedValue { get; set; }
        /// <summary>الأحدث من: نسبة مكتوبة في محضر حصر، أو قدّرتها زيارة، أو 100 بكتاب انتهاء الأعمال</summary>
        public decimal? EstimatedPercent { get; set; }
        public DateTime? EstimatedAt { get; set; }

        public DateTime? LastVisitAt { get; set; }
        /// <summary>أقرب زيارة مسجّلة، وإلا الموعد الذي حددته آخر زيارة (وقد يكون فات)</summary>
        public DateTime? NextVisitAt { get; set; }
        /// <summary>زيارات حان موعدها ولم تُدخل نتائجها</summary>
        public int? VisitsAwaitingResults { get; set; }

        /// <summary>ملاحظات مفتوحة، ومنها ما فات موعد معالجته، ومنها العاجلة</summary>
        public int? OpenFindings { get; set; }
        public int? OverdueFindings { get; set; }
        public int? UrgentFindings { get; set; }
    }
}
