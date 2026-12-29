namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>
    /// رأس الوثيقة، وهو واحد لكل الأنواع: قائمة الوثائق وتفاصيل الأنواع البسيطة تعيده وحده، وما له تفاصيل (زيارة، حصر، مواد،
    /// استلام، غرامة…) يعيده في حقله document ومعه تفاصيله.
    /// </summary>
    public class SupervisionDocumentDto
    {
        public int Id { get; set; }
        /// <summary>بيانات المشروع فارغة لقراري لجنتي الفض (60 و61): يغطيان كل عمليات الفرع</summary>
        public int? ProjectId { get; set; }
        public string? ProjectCode { get; set; }
        public string? ProjectName { get; set; }
        public int? ProjectStatus { get; set; }
        public int BranchId { get; set; }
        /// <summary>null = وثيقة تخص المشروع كله، أو عملية تعاقد</summary>
        public SupervisionDocumentContractDto? Contract { get; set; }
        /// <summary>عملية التعاقد: لمحضر الجلسة وكتاب الترسية وإخطارها</summary>
        public SupervisionDocumentTenderDto? Tender { get; set; }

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
        /// <summary>آخر يوم تعمل فيه لجنة الفض، أو مهلة الفائز في إخطار الترسية</summary>
        public DateTime? ValidUntil { get; set; }
        public string? Summary { get; set; }

        /// <summary>1 مسودة، 2 بانتظار التواقيع، 3 مؤرشفة، 4 مرفوضة، 5 ملغاة</summary>
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        /// <summary>سبب الإلغاء، أو آخر رفض، أو آخر إعادة إلى مسودة</summary>
        public string? StatusReason { get; set; }

        /// <summary>تُرسل للتوقيع الإلكتروني (وثائق الإدارة)؛ false = ورقة تُؤرشف بصورتها الموقّعة</summary>
        public bool IsElectronic { get; set; }
        /// <summary>آخر إرسال للتوقيع</summary>
        public DateTime? SubmittedAt { get; set; }
        /// <summary>التواقيع الإلكترونية المطلوبة وما تم منها (صفر للمسودة)</summary>
        public int SignaturesCount { get; set; }
        public int SignedCount { get; set; }
        /// <summary>أعضاء لجنة يوقّعون على الورق: لا حساب لهم أو لا صلاحية توقيع (تلزم صورته)</summary>
        public int PaperSigners { get; set; }
        /// <summary>التواقيع بخطواتها — في التفاصيل فقط، وبعد الإرسال</summary>
        public List<SupervisionSignatureDto> Signatures { get; set; } = [];

        public int AttachmentsCount { get; set; }
        /// <summary>رُفعت صورة الورقة الموقّعة</summary>
        public bool HasSignedScan { get; set; }
        /// <summary>تلزمها صورة موقّعة لتُؤرشف</summary>
        public bool NeedsScan { get; set; }

        /// <summary>من وقّع الورقة، أو من خرج إلى الزيارة — في التفاصيل فقط</summary>
        public List<SupervisionPersonDto> People { get; set; } = [];
        /// <summary>أعضاء اللجنة (قرارات التشكيل 1 و40 و47 و60 و61، ولجنتا الجودة 41 والمساحة 42، والمتممون في الجلسة 62) — في التفاصيل فقط</summary>
        public List<SupervisionCommitteeMemberDto> Members { get; set; } = [];
        /// <summary>تنبيهات لا تمنع: تواريخ لا تتسق، تأخر عن المدة، ملاحظات مفتوحة عند الانتهاء، ما ينقص الاستلام — في التفاصيل فقط</summary>
        public List<string> Warnings { get; set; } = [];

        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        /// <summary>اسمي بين من عليها (زيارة خرجتُ إليها)</summary>
        public bool IsMine { get; set; }
        /// <summary>أُدخلت نتائج الزيارة (true لغير الزيارات)</summary>
        public bool ResultsEntered { get; set; }
        /// <summary>ملاحظات العقد المفتوحة، لما ينتظر إغلاقها (مطابقة الكشوف والاستلام النهائي)؛ صفر لغيره</summary>
        public int OpenFindings { get; set; }

        /// <summary>المسودة والمرفوضة</summary>
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public bool CanAttach { get; set; }
        /// <summary>إرسالها للتوقيع (في القوائم: ما عدا اكتمال محتواها، وفي التفاصيل كاملاً)</summary>
        public bool CanSubmit { get; set; }
        /// <summary>ما ينقصها حتى تُرسل للتوقيع؛ null = جاهزة أو لا تُرسل</summary>
        public string? SubmitBlockedReason { get; set; }
        /// <summary>للورقة، ولوثيقة اكتملت تواقيعها ونقصتها صورتها (وما لا ينقصها شيء يُؤرشف بآخر توقيع)</summary>
        public bool CanArchive { get; set; }
        /// <summary>ما ينقصها حتى تُؤرشف؛ null = جاهزة، أو ليست مما يُؤرشف الآن</summary>
        public string? ArchiveBlockedReason { get; set; }
        /// <summary>مؤرشفة تعود لتصحيحها، أو بانتظار التواقيع تُسحب</summary>
        public bool CanReturnToDraft { get; set; }
    }
}
