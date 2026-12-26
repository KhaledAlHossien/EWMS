namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionContractorFilterDto
    {
        /// <summary>الاسم أو الشركة أو الرقم الوطني أو السجل أو الهاتف</summary>
        public string? Search { get; set; }
        public int? Kind { get; set; }
        public int? Status { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
