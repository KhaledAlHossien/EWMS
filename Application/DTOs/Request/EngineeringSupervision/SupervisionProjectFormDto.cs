namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>
    /// مشروع الإشراف. مع studyProjectId (عند الفتح) تُنسخ الهوية من الدراسة ويُتجاهل ما أُرسل منها: الكود والاسم والجهتان
    /// والمحافظة والمنطقة وطبيعة المشروع، والموقع إن كان للدراسة موقع. وتبقى مقفلة في التعديل.
    /// </summary>
    public class SupervisionProjectFormDto
    {
        /// <summary>عند الفتح ولنظرة المؤسسة فقط؛ غيرها يفتحه في فرعه</summary>
        public int? BranchId { get; set; }
        /// <summary>الدراسة المسلَّمة (من ReadyStudies) — عند الفتح فقط؛ فارغ = مشروع قائم بلا دراسة</summary>
        public int? StudyProjectId { get; set; }

        public int ExecutingBranchId { get; set; }
        public int? SiteId { get; set; }
        public int? FollowerUserId { get; set; }

        // ----- الهوية: لمشروع بلا دراسة -----
        public string? Code { get; set; }
        public string? Name { get; set; }
        /// <summary>الجهة المالكة من القائمة، أو اسمها في ownerName إن لم تكن فيها</summary>
        public int? OwnerBeneficiaryId { get; set; }
        public string? OwnerName { get; set; }
        /// <summary>الجهة الفرعية من قائمة الجهة المالكة، أو اسمها في subOwnerName</summary>
        public int? SubBeneficiaryId { get; set; }
        public string? SubOwnerName { get; set; }
        public string? GovernorateCode { get; set; }
        public string? Area { get; set; }
        /// <summary>1 إنشاء، 2 صيانة وترميم، 3 إنشاء وصيانة وترميم</summary>
        public int WorkType { get; set; }

        // ----- أمر التنفيذ (إلزامي) والعقد مع الجهة المالكة -----
        public string ExecutionOrderNumber { get; set; } = string.Empty;
        public DateTime ExecutionOrderDate { get; set; }
        public string? OwnerContractNumber { get; set; }
        public DateTime? OwnerContractDate { get; set; }

        public string? Notes { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
