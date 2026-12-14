namespace Application.DTOs.Response.CentralStudies
{
    public class ProjectDepartmentDto
    {
        public int Id { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public string AddedByName { get; set; } = string.Empty;
        public DateTime AddedAt { get; set; }
        public List<ProjectMemberDto> Members { get; set; } = [];
        /// <summary>مكاتب القسم (لاختيار هدف «مكتب» في المهمة)</summary>
        public List<StudyOfficeOptionDto> Offices { get; set; } = [];
        /// <summary>المستخدم الحالي يعيّن أعضاء هذا القسم (رئيسه)</summary>
        public bool CanManageMembers { get; set; }
    }
}
