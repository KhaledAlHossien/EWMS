namespace Application.DTOs.Request.CentralStudies
{
    public class ResponseBuildingDetailFormDto
    {
        public string Code { get; set; } = string.Empty;
        public string Function { get; set; } = string.Empty;
        /// <summary>مساحة المبنى الواحد</summary>
        public decimal Area { get; set; }
        /// <summary>عدد تكرارات المبنى، 1 إن لم يُرسل</summary>
        public int Repetitions { get; set; } = 1;
        public string? Note { get; set; }
    }
}
