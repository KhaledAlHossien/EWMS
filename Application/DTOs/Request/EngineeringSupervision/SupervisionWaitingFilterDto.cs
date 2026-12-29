namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionWaitingFilterDto
    {
        /// <summary>لنظرة المؤسسة؛ غيرها فرعه وحده</summary>
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        /// <summary>SupervisionWaitingStep</summary>
        public int? Step { get; set; }
        /// <summary>المتأخرة عن مهلة الخطوة وحدها</summary>
        public bool LateOnly { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
