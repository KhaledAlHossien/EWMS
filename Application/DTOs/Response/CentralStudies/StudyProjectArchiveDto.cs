namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>
    /// صفحة «الطباعة والأرشفة» (2026-12-05): بعد تأكيد الجدول الزمني لتنفيذ المشروع يعرض مكتب الطباعة والأرشفة مخططات المشروع كلها بملفاتها
    /// ليطبعها (PDF والصور) أو ينزّلها (ما لا يُطبع من المتصفح)، ثم يؤكد الخطوة فيُرسَل المشروع للتسليم.
    /// </summary>
    public class StudyProjectArchiveDto
    {
        public int ProjectId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public int QualityPhase { get; set; }
        public string QualityPhaseName { get; set; } = string.Empty;
        public int Track { get; set; }
        public string TrackName { get; set; } = string.Empty;
        public string StudyBranchName { get; set; } = string.Empty;
        /// <summary>اسم الموظف أو الاسم من خارج النظام (ExternalManagerName غير فارغ حينها)</summary>
        public string ManagerName { get; set; } = string.Empty;
        public string? ExternalManagerName { get; set; }
        public DateTime? ScheduleSubmittedAt { get; set; }
        public string? ScheduleSubmittedByName { get; set; }
        public DateTime? ScheduleApprovedAt { get; set; }
        public string? ScheduleApprovedByName { get; set; }
        public DateTime? ArchivedAt { get; set; }
        public string? ArchivedByName { get; set; }
        /// <summary>مكتب الطباعة والأرشفة (ArchiveStudyProjectDrawings) والمشروع جارٍ بعد اكتمال تواقيع الجدول الزمني لتنفيذ المشروع (الخطوة 4)</summary>
        public bool CanConfirm { get; set; }
        /// <summary>خط الخطوات (عقدتا الطباعة والأرشفة وتسليم المشروع بعد المخطط الزمني)</summary>
        public StudyChainDto? Chain { get; set; }
        public List<StudyArchiveDrawingDto> Drawings { get; set; } = [];
        /// <summary>
        /// تقرير ضبط الجودة الذي اعتُمدت به الجودة (PDF، يُطبع ويُؤرشف مع المخططات) — null للمشاريع التي سبقت التقرير الإلزامي.
        /// الملف من StudyProjects/QualityReport/{id}
        /// </summary>
        public StudyQualityReportDto? QualityReport { get; set; }
        public DateTime? QualityApprovedAt { get; set; }
        public string? QualityApprovedByName { get; set; }
    }
}
