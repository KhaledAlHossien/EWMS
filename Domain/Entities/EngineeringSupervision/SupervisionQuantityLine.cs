namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// كمية بند من العقد في محضر الحصر، ولكل فريق عموده. المعتمد في الحساب قياس قسم المساحة (الحصر الفعلي)، وإلا فريق الإشراف،
    /// وإلا فريق التنفيذ؛ ما رفعه المقاول يُقارن به ولا يُحسب. الفروق تُحسب ولا تُخزَّن.
    /// </summary>
    public class SupervisionQuantityLine
    {
        public int Id { get; set; }

        public int ReportId { get; set; }
        public SupervisionQuantityReport Report { get; set; } = null!;
        public int ContractItemId { get; set; }
        public SupervisionContractItem ContractItem { get; set; } = null!;

        public decimal? ExecutionQuantity { get; set; }
        public decimal? SupervisionQuantity { get; set; }
        /// <summary>قياس فريق المساحة في PC_03_02</summary>
        public decimal? SurveyQuantity { get; set; }
        public decimal? ContractorQuantity { get; set; }
        public string? Note { get; set; }
    }
}
