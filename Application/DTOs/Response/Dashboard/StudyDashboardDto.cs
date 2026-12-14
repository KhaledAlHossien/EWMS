namespace Application.DTOs.Response.Dashboard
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
}
