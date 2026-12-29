using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// تأمين أو كفالة: محجوزة حتى يُقرَّر الإفراج عنها أو مصادرتها. مالك واحد (قيد CHECK): عقد، أو عرض في عملية تعاقد
    /// (وتأمينه أولي دائماً).
    /// </summary>
    public class SupervisionGuarantee
    {
        public int Id { get; set; }

        public int? ContractId { get; set; }
        public SupervisionContract? Contract { get; set; }
        public int? BidId { get; set; }
        public SupervisionBid? Bid { get; set; }

        public SupervisionGuaranteeKind Kind { get; set; }
        public SupervisionGuaranteeForm Form { get; set; }
        /// <summary>رقم الكفالة أو الإيصال</summary>
        public string? Number { get; set; }
        public string? BankName { get; set; }
        public decimal Amount { get; set; }
        public SupervisionCurrency Currency { get; set; }
        public DateTime IssueDate { get; set; }
        /// <summary>null = سارية حتى تُعاد</summary>
        public DateTime? ExpiryDate { get; set; }

        public SupervisionGuaranteeStatus Status { get; set; }
        /// <summary>قرار الإفراج أو المصادرة: تاريخه (إلزامي معهما — قيد CHECK) وسببه ومن سجّله</summary>
        public DateTime? DecisionDate { get; set; }
        public string? DecisionReason { get; set; }
        public int? DecidedByUserId { get; set; }
        public User? DecidedBy { get; set; }

        /// <summary>تنبيها قرب الانتهاء، مرة لكل تاريخ انتهاء (يُمسحان إن تغيّر)</summary>
        public DateTime? FirstAlertAt { get; set; }
        public DateTime? SecondAlertAt { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
