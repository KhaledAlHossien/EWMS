namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>عقد قائم اقتربت زيادات أوامر تغييره أو نواقصها من حدها أو تجاوزته</summary>
    public class SupervisionContractLimitDto
    {
        public int ContractId { get; set; }
        public string? ContractNumber { get; set; }
        public string ContractTitle { get; set; } = string.Empty;
        public string ContractorName { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public string CurrencyName { get; set; } = string.Empty;
        /// <summary>القيمة الأصلية التي يُحسب منها الحد</summary>
        public decimal Value { get; set; }
        public SupervisionChangeLimitDto Limit { get; set; } = new();
        /// <summary>«زيادات أوامر التغيير 22% من قيمة العقد: اقتربت من حدها (25%)»</summary>
        public string Notice { get; set; } = string.Empty;
    }
}
