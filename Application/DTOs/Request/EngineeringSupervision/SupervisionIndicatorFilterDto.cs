namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionIndicatorFilterDto
    {
        /// <summary>أول يوم وآخر يوم في الفترة؛ فارغان = الشهر الحالي كاملاً</summary>
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        /// <summary>لنظرة المؤسسة؛ غيرها فرعه وحده</summary>
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        /// <summary>SupervisionTenderPath</summary>
        public int? Path { get; set; }
        public int? ContractorId { get; set; }
        /// <summary>من SupervisionDashboards/RequestingParties</summary>
        public string? RequestingParty { get; set; }
    }
}
