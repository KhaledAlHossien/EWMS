namespace Application.DTOs.Response.AssignedTasks
{
    public class AssignedTaskDetailDto : AssignedTaskCardDto
    {
        public string Description { get; set; } = string.Empty;
        public DateTime? StartedAt { get; set; }

        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public bool CanComment { get; set; }
        /// <summary>تفويض جزء منها لجهة أدنى (رئيس القسم ← مكاتبه، رئيس المكتب ← موظفيه)</summary>
        public bool CanDelegate { get; set; }

        public List<AssignedTaskCardDto> SubTasks { get; set; } = [];
        public List<AssignedTaskActivityDto> Activities { get; set; } = [];

        public List<AssignedTaskAttachmentDto> Attachments { get; set; } = [];
        /// <summary>مرفقات المهمة الأصل للقراءة فقط (للمهمة الفرعية المفوَّضة)</summary>
        public List<AssignedTaskAttachmentDto> ParentAttachments { get; set; } = [];
        public List<ChecklistItemDto> Checklist { get; set; } = [];
        /// <summary>يرفق ملفاً: كل من يطّلع على المهمة قبل «تم التنفيذ»</summary>
        public bool CanAttach { get; set; }
        /// <summary>يضيف بنوداً ويعلّم عليها: المُسنِد والمنفِّذ قبل «تم التنفيذ»</summary>
        public bool CanManageChecklist { get; set; }
        /// <summary>بانتظار المراجعة ولستُ مراجِعها: لا أعدّل فيها حتى يعتمدها المُسنِد أو يعيدها</summary>
        public bool ReviewLocked { get; set; }
        public bool CanClaim { get; set; }
        public bool CanRelease { get; set; }
    }
}
