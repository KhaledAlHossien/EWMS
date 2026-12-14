using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// اعتماد المخططات الأولي (CDA) — واحد لكل نسخة معمارية. يوقّعه القسم المرسل ثم إدارة التصميم ثم ضبط الجودة،
    /// والقرار النهائي يُشتق من تواقيعهم ويُنقل إلى النسخة والمخطط.
    /// </summary>
    public class DesignApproval
    {
        public int Id { get; set; }

        public int VersionId { get; set; }
        public ArchitecturalVersion Version { get; set; } = null!;

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;

        public string CdaNumber { get; set; } = string.Empty;   // CDA-26-0001
        public DateTime CdaDate { get; set; }
        public string? Content { get; set; }
        public string? TechnicalNotes { get; set; }
        public StudyDecision Decision { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
