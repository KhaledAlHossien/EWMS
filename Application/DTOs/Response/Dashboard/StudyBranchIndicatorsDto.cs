namespace Application.DTOs.Response.Dashboard
{
    public class StudyBranchIndicatorsDto
    {
        public int StudyBranchId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Code { get; set; }
        public int Total { get; set; }
        public StudyStageCountsDto Counts { get; set; } = new();
        /// <summary>مجموع جداول التكلفة بالليرة للردود المعتمدة في الدراسات غير الملغاة</summary>
        public decimal EstimatedCostSyp { get; set; }
        /// <summary>ردود بالدولار بلا سعر صرف، فلا تدخل في المجموع</summary>
        public int UnconvertedCostCount { get; set; }
    }
}
