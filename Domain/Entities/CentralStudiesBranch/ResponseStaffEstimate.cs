namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>الكادر المقترح: عدد المهندسين لكل اختصاص (اختصاص مرة واحدة لكل رد)</summary>
    public class ResponseStaffEstimate
    {
        public int ResponseId { get; set; }
        public int DisciplineId { get; set; }
        public EngineeringDiscipline Discipline { get; set; } = null!;
        public int StaffCount { get; set; }
    }
}
