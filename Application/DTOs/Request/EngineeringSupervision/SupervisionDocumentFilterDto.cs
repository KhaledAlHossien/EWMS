namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionDocumentFilterDto
    {
        /// <summary>رقم النظام أو رقم الورقة أو الملخص أو كود المشروع أو اسمه</summary>
        public string? Search { get; set; }
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        public int? ContractId { get; set; }
        /// <summary>وثائق عقوده كلها (إنذاراته وغراماته وتقييماته…)</summary>
        public int? ContractorId { get; set; }
        public int? TenderId { get; set; }
        public int? Kind { get; set; }
        public int? Status { get; set; }
        public int? Source { get; set; }
        /// <summary>مؤرشفة ولم تنتهِ مدتها (قرارا لجنتي الفض: اللجان التي تعمل الآن)</summary>
        public bool ValidNow { get; set; }
        /// <summary>مسودات لم تُرفع صورتها الموقّعة بعد</summary>
        public bool AwaitingScan { get; set; }
        /// <summary>من تاريخ الورقة وإليه</summary>
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
