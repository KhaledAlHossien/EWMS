using Domain.Entities.Identity;
using Domain.Entities.Organization;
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

        /// <summary>فرع الإشراف: من المشروع، وللجنتي الفض فرع من شكّلهما</summary>
        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        /// <summary>فارغ لقراري لجنتي الفض وحدهما: يغطيان كل عمليات الفرع (قيد CHECK)</summary>
        public int? ProjectId { get; set; }
        public SupervisionProject? Project { get; set; }

        /// <summary>اختياري لوثائق المشروع كله (استلام الموقع من المالك، لجنة التنفيذ، الكتب)، وإلزامي للباقي (قيد CHECK)</summary>
        public int? ContractId { get; set; }
        public SupervisionContract? Contract { get; set; }

        /// <summary>عملية التعاقد: إلزامية لمحضر الجلسة وكتاب الترسية وإخطارها (قيد CHECK)</summary>
        public int? TenderId { get; set; }
        public SupervisionTender? Tender { get; set; }

        /// <summary>لإخطار الترسية وحده: كتاب الترسية الذي يُخطر به (بعد انسحاب الفائز يصير للعملية كتابان)</summary>
        public int? AwardDocumentId { get; set; }
        public SupervisionTenderAward? NoticeOf { get; set; }

        /// <summary>لملحق العقد وحده: أمر التغيير الذي صدر عنه (ملحق واحد لكل أمر)</summary>
        public int? ChangeDocumentId { get; set; }
        public SupervisionContractChange? AnnexOf { get; set; }

        public SupervisionDocumentKind Kind { get; set; }
        public SupervisionDocumentSource Source { get; set; }

        /// <summary>رقم النظام: P03-26-0001</summary>
        public string Number { get; set; } = string.Empty;
        /// <summary>الرقم المكتوب على الورقة</summary>
        public string? PaperNumber { get; set; }
        /// <summary>تاريخ الورقة (وللزيارة يوم تنفيذها، وقبله يوم موعدها)</summary>
        public DateTime DocumentDate { get; set; }
        /// <summary>التاريخ المؤثر: المباشرة المعتمدة في P_02، والانتهاء الفعلي في P_06، ويوم الكشف في محضر استلام مقبول، ويوم اعتماد أمر التغيير</summary>
        public DateTime? EffectiveDate { get; set; }
        /// <summary>تاريخ تسليم الموقع في P_02</summary>
        public DateTime? SiteHandoverDate { get; set; }
        /// <summary>آخر يوم تعمل فيه لجنة الفض، أو مهلة الفائز في إخطار الترسية</summary>
        public DateTime? ValidUntil { get; set; }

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
        public SupervisionTenderSession? Session { get; set; }
        public SupervisionTenderAward? Award { get; set; }
        public SupervisionContractChange? Change { get; set; }
        public SupervisionWarning? Warning { get; set; }
    }
}
