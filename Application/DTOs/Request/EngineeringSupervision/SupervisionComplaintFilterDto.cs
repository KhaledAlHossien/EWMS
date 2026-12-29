namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionComplaintFilterDto
    {
        /// <summary>نص التظلم أو المقاول أو رقم العملية أو موضوعها</summary>
        public string? Search { get; set; }
        public int? Decision { get; set; }
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        public int? TenderId { get; set; }
        public int? ContractorId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
