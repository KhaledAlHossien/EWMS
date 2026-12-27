namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>
    /// رأس الوثيقة، وهو واحد لكل الأنواع: قائمة الوثائق وتفاصيل الأنواع البسيطة تعيده وحده، والزيارة ومحضر الحصر ومطابقة المواد
    /// تعيده في حقلها document ومعه تفاصيلها.
    /// </summary>
    public class SupervisionDocumentDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public int ProjectStatus { get; set; }
        public int BranchId { get; set; }
        /// <summary>null = وثيقة تخص المشروع كله</summary>
        public SupervisionDocumentContractDto? Contract { get; set; }

        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        /// <summary>رمز النموذج الورقي (P_02_02)؛ null = لا نموذج له</summary>
        public string? PaperCode { get; set; }
        public int Source { get; set; }
        public string SourceName { get; set; } = string.Empty;

        /// <summary>رقم النظام، ثم الرقم المكتوب على الورقة</summary>
        public string Number { get; set; } = string.Empty;
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        public DateTime? EffectiveDate { get; set; }
        public DateTime? SiteHandoverDate { get; set; }
        public string? Summary { get; set; }

        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        /// <summary>سبب الإلغاء، أو سبب آخر إعادة إلى مسودة</summary>
        public string? StatusReason { get; set; }

        public int AttachmentsCount { get; set; }
        /// <summary>رُفعت صورة الورقة الموقّعة (شرط الأرشفة)</summary>
        public bool HasSignedScan { get; set; }

        /// <summary>من وقّع الورقة، أو من خرج إلى الزيارة — في التفاصيل فقط</summary>
        public List<SupervisionPersonDto> People { get; set; } = [];
        /// <summary>أعضاء اللجنة (للنوع 1) — في التفاصيل فقط</summary>
        public List<SupervisionCommitteeMemberDto> Members { get; set; } = [];
        /// <summary>تنبيهات لا تمنع: تواريخ لا تتسق، تأخر عن المدة، ملاحظات مفتوحة عند الانتهاء — في التفاصيل فقط</summary>
        public List<string> Warnings { get; set; } = [];

        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        /// <summary>اسمي بين من عليها (زيارة خرجتُ إليها)</summary>
        public bool IsMine { get; set; }
        /// <summary>أُدخلت نتائج الزيارة (true لغير الزيارات)</summary>
        public bool ResultsEntered { get; set; }

        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public bool CanAttach { get; set; }
        public bool CanArchive { get; set; }
        /// <summary>ما ينقص مسودةً حتى تُؤرشف؛ null = جاهزة (أو ليست مسودة)</summary>
        public string? ArchiveBlockedReason { get; set; }
        public bool CanReturnToDraft { get; set; }
    }
}
