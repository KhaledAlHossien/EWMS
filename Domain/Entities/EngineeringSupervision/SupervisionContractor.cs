using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// مقاول أو استشاري أو مزوّد. سجل مشترك بين الأفرع كسجل المواقع، فالحرمان من التعاقد يسري على كل العمليات.
    /// تُحفظ تواريخ انتهاء وثائقه فقط (لا إصدارها): المهم صلاحيتها، والنظام يرفض أي تاريخ قبل 2024/12/08.
    /// </summary>
    public class SupervisionContractor
    {
        public int Id { get; set; }
        public SupervisionContractorKind Kind { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? CompanyName { get; set; }
        /// <summary>الرقم الوطني — فريد إن وُجد</summary>
        public string? NationalId { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? Specialty { get; set; }
        /// <summary>السجل التجاري أو الصناعي — فريد إن وُجد</summary>
        public string? CommercialRegister { get; set; }
        public DateTime? CommercialRegisterExpiry { get; set; }
        /// <summary>عضوية نقابة المقاولين</summary>
        public string? UnionMembership { get; set; }
        public DateTime? UnionMembershipExpiry { get; set; }
        public decimal? FinancialCapacityUsd { get; set; }

        public SupervisionContractorStatus Status { get; set; }
        /// <summary>سبب الإيقاف أو الحرمان (إلزامي معهما — قيد CHECK) وقراره ومدته؛ StatusUntil فارغ = حتى إشعار آخر</summary>
        public string? StatusReason { get; set; }
        public string? StatusDecisionNumber { get; set; }
        public DateTime? StatusDecisionDate { get; set; }
        public DateTime? StatusUntil { get; set; }

        public string? Notes { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
