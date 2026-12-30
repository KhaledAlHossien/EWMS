namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionContractFilterDto
    {
        /// <summary>رقم العقد أو موضوعه أو المقاول أو كود المشروع أو اسمه</summary>
        public string? Search { get; set; }
        public int? Status { get; set; }
        /// <summary>true = الموقّعة ولو انتهى أمرها (المستلم نهائياً والمفسوخ منها)، false = قيد الإعداد والملغاة</summary>
        public bool? Signed { get; set; }
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        /// <summary>عقود مقاول واحد (صفحة المقاول)</summary>
        public int? ContractorId { get; set; }
        /// <summary>قيد التنفيذ وتجاوز مدته</summary>
        public bool Delayed { get; set; }
        /// <summary>من تاريخ التوقيع وإليه</summary>
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
