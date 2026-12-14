using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// سجل الدراسة: إلحاقي، لكل ما يحدث من الطلب حتى إغلاق المشروع، مجمّع على الطلب (جذر السلسلة).
    /// يحفظ أسباب الإلغاء والرفض ومن فعل ماذا ومتى.
    /// </summary>
    public class StudyActivityLog
    {
        public int Id { get; set; }

        public int RequestId { get; set; }
        public StudyRequest Request { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public StudyEntityType EntityType { get; set; }
        public int EntityId { get; set; }
        public StudyLogAction Action { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Details { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
