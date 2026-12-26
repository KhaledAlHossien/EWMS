namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionReadyStudyFilterDto
    {
        /// <summary>كود الدراسة أو اسمها أو جهتها</summary>
        public string? Search { get; set; }
        public string? GovernorateCode { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
