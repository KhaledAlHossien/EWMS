namespace Application.DTOs.Response.CentralStudies
{
    public class StudyDrawingDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DrawingNumber { get; set; } = string.Empty;
        public DateTime DrawingDate { get; set; }
        public string? Description { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int? OfficeId { get; set; }
        public string? OfficeName { get; set; }
        public int PreparedByUserId { get; set; }
        public string PreparedByName { get; set; } = string.Empty;
        public int? BasedOnVersionId { get; set; }
        public string? BasedOnVersionLabel { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public bool CanEdit { get; set; }
        public bool CanReview { get; set; }
        /// <summary>مخطط مشروع فرع جغرافي: رفعه التنسيق والارتباط كما ورد، فهو معتمد عند رفعه بلا مراجعة ولا CDA (2026-12-05)</summary>
        public bool IsRegional { get; set; }
        /// <summary>فرع الدراسة الذي أعدّ المخطط (الشمالية…) — للأفرع الجغرافية فقط، وnull في المركزية</summary>
        public string? SourceBranchName { get; set; }
        /// <summary>للمعماري فقط (في التفاصيل)</summary>
        public List<ArchitecturalVersionDto> Versions { get; set; } = [];
    }
}
