using Domain.Entities.Identity;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>مهندس مخصص للدراسة (المهندس مرة واحدة لكل أمر)</summary>
    public class StartOrderEngineer
    {
        public int StartOrderId { get; set; }
        public int EngineerUserId { get; set; }
        public User Engineer { get; set; } = null!;
        public int DisciplineId { get; set; }
        public EngineeringDiscipline Discipline { get; set; } = null!;
    }
}
