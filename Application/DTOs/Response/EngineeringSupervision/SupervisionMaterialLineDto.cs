namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionMaterialLineDto
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
        public string? MaterialCode { get; set; }
        public string Material { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal WithdrawnQuantity { get; set; }
        public decimal ExecutedQuantity { get; set; }
        public decimal ReturnedQuantity { get; set; }
        /// <summary>المسحوبة − المنفذة − المعادة (سالب = نُفّذ وأُعيد أكثر مما سُحب)</summary>
        public decimal DifferenceQuantity { get; set; }
        public decimal? UnitPrice { get; set; }
        /// <summary>الفرق × السعر الإفرادي؛ null بلا سعر</summary>
        public decimal? DifferenceValue { get; set; }
        public string? ProposedAction { get; set; }
    }
}
