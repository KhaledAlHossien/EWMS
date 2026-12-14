namespace Application.DTOs.Request.AssignedTasks
{
    /// <summary>ربط بسجل: Reference رقم الطلب/الإجازة كما يظهر («MR-2026-00012» أو «12»)، أو EntityId مباشرة (موقع)</summary>
    public class AddTaskLinkRequestDto
    {
        /// <summary>MaintenanceRequest | Vacation | Site</summary>
        public string EntityType { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public int? EntityId { get; set; }
    }
}
