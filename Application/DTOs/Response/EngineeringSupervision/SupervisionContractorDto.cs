namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionContractorDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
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
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string? StatusReason { get; set; }
        public string? StatusDecisionNumber { get; set; }
        public DateTime? StatusDecisionDate { get; set; }
        /// <summary>آخر يوم في الإيقاف أو الحرمان؛ بعده يصير مؤهلاً من جديد (isEligible) ولو بقيت الحالة</summary>
        public DateTime? StatusUntil { get; set; }
        /// <summary>يُتعاقد معه اليوم</summary>
        public bool IsEligible { get; set; }
        public List<string> Warnings { get; set; } = [];
        public string? Notes { get; set; }
        /// <summary>كل عقوده في كل الأفرع، والقائم منها (غير المنتهي)</summary>
        public int ContractsCount { get; set; }
        public int OpenContractsCount { get; set; }
        /// <summary>من بطاقات تقييمه المؤرشفة في كل الأفرع؛ null = لا بطاقات، أو لا صلاحية لعرض التقييمات</summary>
        public SupervisionContractorRatingDto? Rating { get; set; }
        /// <summary>إنذاراته المعتمدة في كل الأفرع؛ null = لا إنذار، أو لا صلاحية لعرض الإنذارات</summary>
        public SupervisionContractorWarningsDto? WarningLetters { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public bool CanChangeStatus { get; set; }
    }
}
