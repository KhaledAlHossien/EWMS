using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.DeviceInventory;
using Domain.Entities.Identity;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// مشروع الإشراف: يُفتح عند وصول أمر التنفيذ (رقمه وتاريخه إلزاميان)، من دراسة مسلَّمة (تُنسخ بياناتها، ومشروع واحد لكل
    /// دراسة) أو لمشروع قائم بلا دراسة. له عقد أو أكثر، وكل وثيقة ميدان واستلام تتبع عقداً (قرارا المستخدم 2026-12-26).
    /// </summary>
    public class SupervisionProject
    {
        public int Id { get; set; }

        /// <summary>فرع الإشراف: حدّ الصلاحيات</summary>
        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        /// <summary>الدراسة المسلَّمة — null = مشروع قائم بلا دراسة في النظام</summary>
        public int? StudyProjectId { get; set; }
        public StudyProject? StudyProject { get; set; }
        /// <summary>إصدار الدراسة عند فتح المشروع (V1، V2…)</summary>
        public int? StudyVersion { get; set; }

        public int ExecutingBranchId { get; set; }
        public SupervisionExecutingBranch ExecutingBranch { get; set; } = null!;

        /// <summary>الموقع في سجل المواقع المشترك (يظهر المشروع على خريطة الفرع)</summary>
        public int? SiteId { get; set; }
        public Site? Site { get; set; }

        /// <summary>الموظف المتابع: تصله تنبيهات المشروع</summary>
        public int? FollowerUserId { get; set; }
        public User? Follower { get; set; }

        /// <summary>فريد داخل فرع الإشراف؛ من الدراسة إن وُجدت</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        /// <summary>الجهة المالكة من قائمة الجهات المستفيدة، وOwnerName نسخة اسمها وقت الفتح (أو اسم مكتوب بلا قائمة)</summary>
        public int? OwnerBeneficiaryId { get; set; }
        public StudyBeneficiary? OwnerBeneficiary { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public int? SubBeneficiaryId { get; set; }
        public StudySubBeneficiary? SubBeneficiary { get; set; }
        public string? SubOwnerName { get; set; }

        /// <summary>رمز المحافظة من القائمة الثابتة (SY01…SY14)</summary>
        public string GovernorateCode { get; set; } = string.Empty;
        public string? Area { get; set; }
        /// <summary>طبيعة المشروع — النوع نفسه في الدراسات</summary>
        public StudyWorkType WorkType { get; set; }

        /// <summary>أمر التنفيذ: لا يُفتح المشروع قبل وصوله</summary>
        public string ExecutionOrderNumber { get; set; } = string.Empty;
        public DateTime ExecutionOrderDate { get; set; }

        /// <summary>العقد مع الجهة المالكة (غير عقود المقاولين)</summary>
        public string? OwnerContractNumber { get; set; }
        public DateTime? OwnerContractDate { get; set; }

        public SupervisionProjectStatus Status { get; set; }
        /// <summary>آخر تنبيه بانقطاع التحديث — لا يتكرر ما لم يُحدَّث المشروع بعده</summary>
        public DateTime? StaleNotifiedAt { get; set; }
        public string? Notes { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<SupervisionBoq> Boqs { get; set; } = [];
        public List<SupervisionContract> Contracts { get; set; } = [];
    }
}
