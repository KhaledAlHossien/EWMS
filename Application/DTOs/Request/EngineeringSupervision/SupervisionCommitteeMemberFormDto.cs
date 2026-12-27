namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionCommitteeMemberFormDto
    {
        /// <summary>موظف من فرع الإشراف (ويُهمل name)، أو اسم كما كُتب على القرار</summary>
        public int? UserId { get; set; }
        public string? Name { get; set; }
        /// <summary>1 رئيس اللجنة (واحد)، 2 عضو</summary>
        public int Role { get; set; }
        public string? JobTitle { get; set; }
    }
}
