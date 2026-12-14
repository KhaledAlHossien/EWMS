using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>نسخة المخطط المعماري (Draft-N) — للمعماري فقط؛ رقمها متسلسل داخل المخطط</summary>
    public class ArchitecturalVersion
    {
        public int Id { get; set; }

        public int DrawingId { get; set; }
        public ArchitecturalDrawing Drawing { get; set; } = null!;

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;

        public int VersionNumber { get; set; }
        public DateTime VersionDate { get; set; }
        public string? Content { get; set; }
        public DrawingStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public DesignApproval? DesignApproval { get; set; }
    }
}
