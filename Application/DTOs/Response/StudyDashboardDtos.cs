namespace Application.DTOs.Response
{
    /// <summary>لوحة مؤشرات الدراسات</summary>
    public class StudyDashboardDto
    {
        public string BranchName { get; set; } = string.Empty;
        public int Total { get; set; }
        public StudyStageCountsDto Counts { get; set; } = new();
        public List<StudyBranchIndicatorsDto> ByStudyBranch { get; set; } = [];
        public DateTime GeneratedAt { get; set; }
    }

    public class StudyStageCountsDto
    {
        public int AwaitingAssignment { get; set; }
        public int Assigned { get; set; }
        public int Responded { get; set; }
        public int InDiwan { get; set; }
        public int StartOrdered { get; set; }
        public int Delivered { get; set; }
        public int Cancelled { get; set; }
    }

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
