namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionTenderFilterDto
    {
        /// <summary>رقم العملية أو موضوعها أو رقم الإعلان أو كود المشروع أو اسمه</summary>
        public string? Search { get; set; }
        public int? Status { get; set; }
        public int? Path { get; set; }
        /// <summary>ما لم ينتهِ أمره: من المسودة إلى الترسية</summary>
        public bool Active { get; set; }
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        /// <summary>عمليات قدّم فيها هذا المقاول عرضاً</summary>
        public int? ContractorId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
