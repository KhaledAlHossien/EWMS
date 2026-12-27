namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionFindingFilterDto
    {
        /// <summary>نص الملاحظة أو موقعها أو المسؤول عنها أو كود المشروع أو اسمه</summary>
        public string? Search { get; set; }
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        public int? ContractId { get; set; }
        /// <summary>1 مفتوحة، 2 مغلقة</summary>
        public int? Status { get; set; }
        /// <summary>1 عاجلة، 2 عادية</summary>
        public int? Priority { get; set; }
        /// <summary>المفتوحة التي فات موعد معالجتها</summary>
        public bool Overdue { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
