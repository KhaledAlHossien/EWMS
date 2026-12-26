namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>بيانات المقاول؛ حالته (إيقاف، حرمان) تتغيّر بعمليتها وحدها</summary>
    public class SupervisionContractorFormDto
    {
        /// <summary>1 مقاول، 2 استشاري، 3 مزوّد</summary>
        public int Kind { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? CompanyName { get; set; }
        public string? NationalId { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? Specialty { get; set; }
        public string? CommercialRegister { get; set; }
        public DateTime? CommercialRegisterExpiry { get; set; }
        public string? UnionMembership { get; set; }
        public DateTime? UnionMembershipExpiry { get; set; }
        public decimal? FinancialCapacityUsd { get; set; }
        public string? Notes { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
