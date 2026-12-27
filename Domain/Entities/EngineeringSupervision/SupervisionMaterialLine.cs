namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>مادة في المطابقة. الفرق = المسحوب − المنفَّذ − المعاد، وسعره الإجمالي = الفرق × السعر: يُحسبان ولا يُخزَّنان</summary>
    public class SupervisionMaterialLine
    {
        public int Id { get; set; }

        public int ReportId { get; set; }
        public SupervisionMaterialReport Report { get; set; } = null!;

        public int SortOrder { get; set; }
        public string? MaterialCode { get; set; }
        public string Material { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal WithdrawnQuantity { get; set; }
        public decimal ExecutedQuantity { get; set; }
        public decimal ReturnedQuantity { get; set; }
        public decimal? UnitPrice { get; set; }
        /// <summary>الإجراء المقترح</summary>
        public string? ProposedAction { get; set; }
    }
}
