using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>تظلم عارض من نتيجة في عملية تعاقد، وقرار البت فيه</summary>
    public class SupervisionComplaint
    {
        public int Id { get; set; }

        public int TenderId { get; set; }
        public SupervisionTender Tender { get; set; } = null!;

        public int ContractorId { get; set; }
        public SupervisionContractor Contractor { get; set; } = null!;

        public DateTime FiledAt { get; set; }
        public string Text { get; set; } = string.Empty;

        public SupervisionComplaintDecision Decision { get; set; }
        /// <summary>قرار البت بنصه وتاريخه ومن سجّله (إلزامية مع القبول والرفض — قيد CHECK)</summary>
        public string? DecisionNote { get; set; }
        public DateTime? DecidedAt { get; set; }
        public int? DecidedByUserId { get; set; }
        public User? DecidedBy { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
