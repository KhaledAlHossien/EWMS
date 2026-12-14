namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>بند تكلفة — الإجمالي (الكمية × سعر الوحدة × التكرار) يُحسب ولا يُخزَّن</summary>
    public class ResponseCostItem
    {
        public int Id { get; set; }
        public int ResponseId { get; set; }
        public int SortOrder { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        /// <summary>عدد تكرارات مبنى البند (= تكرار سطر التفاصيل المقابل)</summary>
        public int Repetitions { get; set; } = 1;
    }
}
