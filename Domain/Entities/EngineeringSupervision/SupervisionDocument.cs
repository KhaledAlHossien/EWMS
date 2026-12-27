using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// رأس كل وثيقة مهما كان نوعها: الرقم والتاريخ والحالة والموقّعون والمرفقات. ولما له حقول خاصة جدول تفاصيل بالمفتاح
    /// نفسه (زيارة، حصر، مواد، استلام، غرامة…). وثيقة الفرع التنفيذي ورقة موقّعة تُؤرشف بصورتها، ووثيقة الإدارة تُرسل للتوقيع
    /// الإلكتروني؛ ومتى أُرشفت سرى أثرها على العقد.
    /// </summary>
    public class SupervisionDocument
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public SupervisionProject Project { get; set; } = null!;

        /// <summary>اختياري لوثائق المشروع كله (استلام الموقع من المالك، لجنة التنفيذ، الكتب)، وإلزامي للباقي (قيد CHECK)</summary>
        public int? ContractId { get; set; }
        public SupervisionContract? Contract { get; set; }

        public SupervisionDocumentKind Kind { get; set; }
        public SupervisionDocumentSource Source { get; set; }

        /// <summary>رقم النظام: P03-26-0001</summary>
        public string Number { get; set; } = string.Empty;
        /// <summary>الرقم المكتوب على الورقة</summary>
        public string? PaperNumber { get; set; }
        /// <summary>تاريخ الورقة (وللزيارة يوم تنفيذها، وقبله يوم موعدها)</summary>
        public DateTime DocumentDate { get; set; }
        /// <summary>التاريخ المؤثر: المباشرة المعتمدة في P_02، والانتهاء الفعلي في P_06، ويوم الكشف في محضر استلام مقبول</summary>
        public DateTime? EffectiveDate { get; set; }
        /// <summary>تاريخ تسليم الموقع في P_02</summary>
        public DateTime? SiteHandoverDate { get; set; }

        public SupervisionDocumentStatus Status { get; set; }
        /// <summary>سبب الإلغاء، أو آخر رفض، أو آخر إعادة إلى مسودة</summary>
        public string? StatusReason { get; set; }
        /// <summary>آخر إرسال للتوقيع الإلكتروني (منه يُحسب انتظار الموقّعين)</summary>
        public DateTime? SubmittedAt { get; set; }
        /// <summary>ملخص الورقة أو ملاحظاتها — إلزامي لوثائق الأرشفة التي لا حقول لها</summary>
        public string? Summary { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<SupervisionApproval> Approvals { get; set; } = [];
        public List<SupervisionCommitteeMember> Members { get; set; } = [];
        public SupervisionVisit? Visit { get; set; }
        public SupervisionQuantityReport? QuantityReport { get; set; }
        public SupervisionMaterialReport? MaterialReport { get; set; }
        public SupervisionAcceptance? Acceptance { get; set; }
        public SupervisionPriceMatch? PriceMatch { get; set; }
        public SupervisionInvestmentHandover? InvestmentHandover { get; set; }
        public SupervisionPenalty? Penalty { get; set; }
        public SupervisionEvaluation? Evaluation { get; set; }
    }
}
