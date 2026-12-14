namespace Application.DTOs.Response.AssignedTasks
{
    public class TaskBoardDto
    {
        public string Mode { get; set; } = string.Empty;   // incoming | outgoing | scope
        public bool CanCreate { get; set; }
        public string TargetTypeLabel { get; set; } = string.Empty; // "قسم" / "مكتب" / "موظف"
        /// <summary>كل أنواع الإسناد المتاحة لي (حسب صلاحياتي)</summary>
        public List<TaskTargetTypeDto> TargetTypes { get; set; } = [];
        /// <summary>يظهر تبويب "كل مهام نطاقي"</summary>
        public bool HasScope { get; set; }
        public List<AssignedTaskCardDto> Tasks { get; set; } = [];
    }
}
