using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>عضو في لجنة شكّلها قرار (الوثيقة): موظف في النظام أو اسم من خارجه، واحد منهما بالضبط. رئيس واحد لكل لجنة</summary>
    public class SupervisionCommitteeMember
    {
        public int Id { get; set; }

        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        public int SortOrder { get; set; }

        public int? UserId { get; set; }
        public User? User { get; set; }
        public string? PersonName { get; set; }

        public SupervisionCommitteeRole Role { get; set; }
        public string? JobTitle { get; set; }
    }
}
