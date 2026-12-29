namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionIndicatorSectionDto
    {
        /// <summary>tenders, contracts, contractors, documents, performance</summary>
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public List<SupervisionIndicatorDto> Indicators { get; set; } = [];
    }
}
