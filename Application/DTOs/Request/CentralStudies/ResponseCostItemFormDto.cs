namespace Application.DTOs.Request.CentralStudies
{
    public class ResponseCostItemFormDto
    {
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        /// <summary>تكرار مبنى البند (= تكرار سطر التفاصيل المقابل)، 1 إن لم يُرسل</summary>
        public int Repetitions { get; set; } = 1;
    }
}
