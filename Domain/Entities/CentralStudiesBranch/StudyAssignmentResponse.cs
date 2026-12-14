using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// إشعار الرد على أمر التكليف — رد واحد لكل تكليف ولا يُعاد (AssignmentId فريد).
    /// أجزاؤه (المباني، بنود التكلفة، الكادر، الموارد) تُحذف معه وتُستبدل كاملة عند التعديل.
    /// يوقّعه القسم المتابع ثم التخطيط وإدارة المشاريع. وهو جزءان (النموذج الورقي):
    /// جزء القسم المتابع (المباني، مساحة الموقع، التكلفة المبدئية وجدولها، المدير المقترح، التوصية)
    /// وجزء التخطيط وإدارة المشاريع (الموارد اللوجستية، الكوادر، المدة) — لكل جزء صاحبه الذي يعدّله ويوقّع عليه.
    /// </summary>
    public class StudyAssignmentResponse : IStudyDocument
    {
        public int Id { get; set; }

        /// <summary>رقم إشعار الرد (RSP-26-0001) من عدّاد الترقيم</summary>
        public string ResponseNumber { get; set; } = string.Empty;

        public int AssignmentId { get; set; }
        public StudyAssignment Assignment { get; set; } = null!;

        /// <summary>
        /// مدير المشروع المقترح (اختياري): موظف (ProposedManagerUserId) أو اسم من خارج النظام (ProposedExternalManagerName)، لا الاثنان
        /// (2026-12-12). يأخذه أمر البدء الجديد اقتراحاً.
        /// </summary>
        public int? ProposedManagerUserId { get; set; }
        public User? ProposedManager { get; set; }
        public string? ProposedExternalManagerName { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;

        public DateTime ResponseDate { get; set; }
        public StudyRecommendation Recommendation { get; set; }
        /// <summary>مساحة الموقع العام — حقل واحد للرد كله (جزء القسم المتابع)</summary>
        public decimal? SiteArea { get; set; }
        /// <summary>ملاحظة بجانب مساحة الموقع العام (اختيارية)</summary>
        public string? SiteNote { get; set; }
        /// <summary>التكلفة المبدئية — حقل واحد للرد كله (جزء القسم المتابع)، بجانب مجموع الجدول التفصيلي</summary>
        public decimal? InitialCost { get; set; }
        /// <summary>الأرقام المالية في الرد بالدولار عند تفعيل هذا الحقل؛ الردود السابقة تحتفظ بقيمها.</summary>
        public bool CostsInUsd { get; set; }
        /// <summary>سعر الصرف المدخل يدوياً: ليرات سورية لكل دولار أمريكي.</summary>
        public decimal? UsdToSypRate { get; set; }
        /// <summary>المدة اللازمة بالأيام التقويمية (جزء التخطيط)</summary>
        public int? RequiredDays { get; set; }
        /// <summary>المدة اللازمة لإعداد الدراسة بتقدير مكتب التخطيط (أيام، اختيارية) — حقل منفصل يضعه مكتب التخطيط وحده (2026-12-10)</summary>
        public int? PlanningOfficeDays { get; set; }

        public StudyDocumentStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<ResponseBuilding> Buildings { get; set; } = [];
        public List<ResponseCostItem> CostItems { get; set; } = [];
        public List<ResponseStaffEstimate> StaffEstimates { get; set; } = [];
        public List<ResponseLogisticItem> LogisticItems { get; set; } = [];

        public StudyStartOrder? StartOrder { get; set; }
        public StudyDiwanTransaction? DiwanTransaction { get; set; }
    }
}
