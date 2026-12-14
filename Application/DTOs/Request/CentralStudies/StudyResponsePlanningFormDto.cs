namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>جزء التخطيط وإدارة المشاريع (PUT UpdatePlanning): الكوادر والموارد اللوجستية والمدة</summary>
    public class StudyResponsePlanningFormDto
    {
        public int? RequiredDays { get; set; }
        public List<ResponseStaffFormDto> StaffEstimates { get; set; } = [];
        public List<StudyItemFormDto> LogisticItems { get; set; } = [];
        public byte[]? RowVersion { get; set; }
    }
}
