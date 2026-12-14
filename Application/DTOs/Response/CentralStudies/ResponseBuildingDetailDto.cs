namespace Application.DTOs.Response.CentralStudies
{
    public class ResponseBuildingDetailDto
    {
        public string Code { get; set; } = string.Empty;
        public string Function { get; set; } = string.Empty;
        /// <summary>مساحة المبنى الواحد</summary>
        public decimal Area { get; set; }
        public int Repetitions { get; set; }
        /// <summary>المساحة كاملة = المساحة × التكرار</summary>
        public decimal TotalArea { get; set; }
        public string? Note { get; set; }
    }
}
