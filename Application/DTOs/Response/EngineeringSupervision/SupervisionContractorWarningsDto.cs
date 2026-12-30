namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>إنذارات المقاول المعتمدة في كل الأفرع؛ وتفاصيل ما في فرعي في SupervisionWarnings/GetAll?contractorId=</summary>
    public class SupervisionContractorWarningsDto
    {
        public int Count { get; set; }
        public DateTime LastDate { get; set; }
        public string LastReasonName { get; set; } = string.Empty;
        /// <summary>بعدد كل مخالفة، الأكثر أولاً</summary>
        public List<SupervisionWarningReasonCountDto> Reasons { get; set; } = [];
    }
}
