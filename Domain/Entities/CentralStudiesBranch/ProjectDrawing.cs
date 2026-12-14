using Domain.Entities.Identity;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// المخطط (أب مجرد) — كل نوع صنف مستقل في الكود، وكلها في جدول واحد بعمود تمييز DrawingKind (TPH).
    /// إن احتاج نوع أعمدة خاصة به يُضاف له جدول امتداد 1:1. النوع ثابت بعد الإنشاء.
    /// غير المعماري «مبني على» نسخة معمارية معتمدة (BasedOnVersionId).
    /// </summary>
    public abstract class ProjectDrawing
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        /// <summary>القسم المُصدِر (قسم من أعدّه)</summary>
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;

        public int? OfficeId { get; set; }
        public Office? Office { get; set; }

        public int PreparedByUserId { get; set; }
        public User PreparedBy { get; set; } = null!;

        public int? BasedOnVersionId { get; set; }
        public ArchitecturalVersion? BasedOnVersion { get; set; }

        public DrawingKind Kind { get; protected set; }
        public string Name { get; set; } = string.Empty;
        public string DrawingNumber { get; set; } = string.Empty;
        public DateTime DrawingDate { get; set; }
        public string? Description { get; set; }
        public DrawingStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        /// <summary>صنف المخطط المناسب لنوعه</summary>
        public static ProjectDrawing Create(DrawingKind kind) => kind switch
        {
            DrawingKind.Architectural => new ArchitecturalDrawing(),
            DrawingKind.Structural => new StructuralDrawing(),
            DrawingKind.Mep => new MepDrawing(),
            DrawingKind.Interior => new InteriorDrawing(),
            DrawingKind.Technical => new TechnicalDrawing(),
            _ => throw new ArgumentException("نوع مخطط غير معروف", nameof(kind))
        };
    }
}
