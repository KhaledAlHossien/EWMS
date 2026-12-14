namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>أعلام الإجراءات المشتركة للمستندات</summary>
    public abstract class StudyDocumentDtoBase
    {
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public int CreatedByUserId { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        /// <summary>يُرسل للاعتماد (أو يُسجَّل نهائياً للطلب)</summary>
        public bool CanSubmit { get; set; }
        public bool CanCancel { get; set; }

        /// <summary>في التفاصيل فقط</summary>
        public StudyChainDto? Chain { get; set; }
        public List<StudyApprovalDto> Approvals { get; set; } = [];

        /// <summary>
        /// من يوقّع الآن (المستند بانتظار الاعتماد): حاملو صلاحية الصفة التالية ضمن حدّها، بلا المدير العام. null = لا ينطبق.
        /// قائمة فارغة = لا أحد يملك الصلاحية فيتعثّر المستند.
        /// </summary>
        public List<StudyPersonDto>? NextSigners { get; set; }
        /// <summary>العدد الكلي لمن يوقّع الآن (القائمة مقصوصة)</summary>
        public int NextSignersTotal { get; set; }
        /// <summary>من يصدر المستند التالي (المستند معتمد ولم يصدر التالي): حاملو صلاحية إصداره ضمن حدّها، بلا المدير العام. null = لا ينطبق</summary>
        public List<StudyPersonDto>? NextIssuers { get; set; }
        /// <summary>العدد الكلي لمن يصدر التالي (القائمة مقصوصة)</summary>
        public int NextIssuersTotal { get; set; }
    }
}
