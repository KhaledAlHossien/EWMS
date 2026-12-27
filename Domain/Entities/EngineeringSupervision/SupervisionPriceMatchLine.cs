namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>بند من العقد في مطابقة الكشوف. الفرق وقيمته يُحسبان ولا يُخزَّنان</summary>
    public class SupervisionPriceMatchLine
    {
        public int Id { get; set; }

        public int MatchId { get; set; }
        public SupervisionPriceMatch Match { get; set; } = null!;
        public int ContractItemId { get; set; }
        public SupervisionContractItem ContractItem { get; set; } = null!;

        /// <summary>كميته الإجمالية في الكشوف</summary>
        public decimal StatementsQuantity { get; set; }
        /// <summary>كميته المعتمدة ميدانياً حتى تقرير الكميات المعتمد (يكتبها النظام)</summary>
        public decimal ApprovedQuantity { get; set; }
        /// <summary>سعره في العقد وقت المطابقة (يكتبه النظام)</summary>
        public decimal UnitPrice { get; set; }
        public string? Note { get; set; }
    }
}
