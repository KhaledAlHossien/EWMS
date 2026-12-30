namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionProjectDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        /// <summary>null = مشروع قائم بلا دراسة. مع دراسة تكون هويته منسوخة منها ومقفلة (الكود والاسم والجهتان والمحافظة والمنطقة وطبيعته)</summary>
        public int? StudyProjectId { get; set; }
        /// <summary>إصدار الدراسة عند الفتح، وإصدارها الآن؛ hasNewerStudyVersion = أُعيد فتح الدراسة بعده</summary>
        public int? StudyVersion { get; set; }
        public int? StudyCurrentVersion { get; set; }
        public bool HasNewerStudyVersion { get; set; }

        public int ExecutingBranchId { get; set; }
        public string ExecutingBranchName { get; set; } = string.Empty;
        public int? SiteId { get; set; }
        public string? SiteName { get; set; }
        public int? FollowerUserId { get; set; }
        public string? FollowerName { get; set; }

        public int? OwnerBeneficiaryId { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public int? SubBeneficiaryId { get; set; }
        public string? SubOwnerName { get; set; }
        public string GovernorateCode { get; set; } = string.Empty;
        public string GovernorateName { get; set; } = string.Empty;
        public string? Area { get; set; }
        public int WorkType { get; set; }
        public string WorkTypeName { get; set; } = string.Empty;

        public string ExecutionOrderNumber { get; set; } = string.Empty;
        public DateTime ExecutionOrderDate { get; set; }
        public string? OwnerContractNumber { get; set; }
        public DateTime? OwnerContractDate { get; set; }

        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        /// <summary>سبب آخر تغيير للحالة ووقته (من سجل النشاط) — في التفاصيل فقط</summary>
        public string? StatusReason { get; set; }
        public DateTime? StatusChangedAt { get; set; }

        /// <summary>آخر حدث في سجل المشروع؛ isStale = جارٍ ومضت مدة الإعدادات بلا تحديث</summary>
        public DateTime LastActivityAt { get; set; }
        public bool IsStale { get; set; }

        public int TendersCount { get; set; }
        /// <summary>عمليات تعاقد لم ينتهِ أمرها (تمنع إكمال المشروع وإلغاءه)</summary>
        public int OpenTendersCount { get; set; }
        public int ContractsCount { get; set; }
        /// <summary>عقود لم ينتهِ أمرها (تمنع إكمال المشروع وإلغاءه)</summary>
        public int OpenContractsCount { get; set; }
        /// <summary>عقود مستلمة نهائياً أو مفسوخة: لا يُكمَل المشروع بلا واحد منها على الأقل</summary>
        public int ExecutedContractsCount { get; set; }
        /// <summary>كفالات محجوزة لم يُقرَّر أمرها، ومنها تأمينات عروض التعاقد (تمنع الإكمال)</summary>
        public int HeldGuaranteesCount { get; set; }
        /// <summary>رقم نسخة جدول الكميات المعمول بها؛ null = لا جدول</summary>
        public int? CurrentBoqId { get; set; }
        public int? CurrentBoqVersion { get; set; }
        /// <summary>مرفقات المشروع نفسه (لا مرفقات عقوده وكفالاته)</summary>
        public int AttachmentsCount { get; set; }
        /// <summary>وثائق المشروع وعقوده بكل أنواعها، ومنها ما لم يُؤرشف بعد (مسودة أو تنتظر التواقيع أو مرفوضة)</summary>
        public int DocumentsCount { get; set; }
        public int DraftDocumentsCount { get; set; }
        public SupervisionProjectFollowUpDto FollowUp { get; set; } = new();

        public string? Notes { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        /// <summary>الحالات التي يستطيع نقل المشروع إليها الآن (1 جارٍ، 2 معلّق، 3 مكتمل، 4 ملغى)</summary>
        public List<int> AllowedStatuses { get; set; } = [];
        public bool CanViewStudyFiles { get; set; }
        public bool CanImportBoq { get; set; }
        public bool CanAddContract { get; set; }
        public bool CanAddTender { get; set; }
        /// <summary>إضافة وثيقة من SupervisionDocuments: للمشروع كله، أو لعقد من عقوده (addableDocumentKinds في العقد)</summary>
        public bool CanAddDocument { get; set; }
    }
}
