namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>
    /// متابعة المشروع مجموعةً من عقوده الموقّعة غير المفسوخة. ما يخص الزيارات والملاحظات null لمن لا يرى الزيارات، وتفاصيل كل عقد
    /// في followUp الخاص به.
    /// </summary>
    public class SupervisionProjectFollowUpDto
    {
        /// <summary>
        /// متوسط إنجاز العقود مرجَّحاً بقيمها، وعقد بلا نسبة بعدُ = 0. null = لا نسبة لأي منها، أو عملاتها مختلفة وينقص سعر صرف أحدها
        /// </summary>
        public decimal? ProgressPercent { get; set; }
        /// <summary>كل ما دخل في المتوسط مقيس من محاضر الحصر</summary>
        public bool ProgressIsMeasured { get; set; }
        /// <summary>عقود قيد التنفيذ تجاوزت مدتها، وأكبر تأخير فيها بالأيام</summary>
        public int DelayedContracts { get; set; }
        public int DelayDays { get; set; }

        public DateTime? LastVisitAt { get; set; }
        /// <summary>أقرب موعد زيارة في عقوده (وقد يكون فات)</summary>
        public DateTime? NextVisitAt { get; set; }
        public int? VisitsAwaitingResults { get; set; }
        public int? OpenFindings { get; set; }
        public int? OverdueFindings { get; set; }
        public int? UrgentFindings { get; set; }
    }
}
