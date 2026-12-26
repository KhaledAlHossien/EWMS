using Application.DTOs.Response.CentralStudies;

namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>
    /// ملف الدراسة كما يراه الإشراف (قراءة فقط): المخططات بنسختها المطبوعة وملفاتها، ملفات الجدول الزمني لتنفيذ المشروع، وتقرير
    /// ضبط الجودة. بلا كلف الدراسة ولا مراسلاتها. تُنزَّل الملفات من مسارات SupervisionProjects/Study لا من مسارات الدراسات.
    /// </summary>
    public class SupervisionStudyPackageDto
    {
        public int StudyProjectId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        /// <summary>إصدار الدراسة الآن، والإصدار الذي فُتح عليه مشروع الإشراف</summary>
        public int Version { get; set; }
        public int? OpenedVersion { get; set; }
        /// <summary>حالة الدراسة: 3 مكتملة، 1 جارية = أُعيد فتحها كإصدار أحدث ولم يكتمل بعد</summary>
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string StudyBranchName { get; set; } = string.Empty;
        public string? CoordinatorName { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public string? DeliveredByName { get; set; }
        public List<StudyArchiveDrawingDto> Drawings { get; set; } = [];
        public List<StudyScheduleFileDto> ScheduleFiles { get; set; } = [];
        /// <summary>للجدول ملف XML: يُعرض تفاعلياً من Timeline</summary>
        public bool HasTimeline { get; set; }
        public StudyQualityReportDto? QualityReport { get; set; }
    }
}
