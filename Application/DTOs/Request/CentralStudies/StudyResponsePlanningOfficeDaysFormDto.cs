namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>مدة مكتب التخطيط (PUT PlanningOfficeDays): null يمسحها</summary>
    public class StudyResponsePlanningOfficeDaysFormDto
    {
        public int? PlanningOfficeDays { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
