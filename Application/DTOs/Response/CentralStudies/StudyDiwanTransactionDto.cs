namespace Application.DTOs.Response.CentralStudies
{
    // ==================== معاملة الديوان ====================

    public class StudyDiwanTransactionDto : StudyDocumentDtoBase
    {
        public int Id { get; set; }
        public string TransactionNumber { get; set; } = string.Empty;
        public int ResponseId { get; set; }
        public string ResponseNumber { get; set; } = string.Empty;
        public int ResponseStatus { get; set; }
        public int AssignmentId { get; set; }
        public string AssignmentNumber { get; set; } = string.Empty;
        public string? ProjectCode { get; set; }
        public int RequestId { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string MainBeneficiary { get; set; } = string.Empty;
        public string? SubBeneficiary { get; set; }
        /// <summary>التوصية الفنية للرد: «غير متاح» يغلق السلسلة بلا أمر بدء</summary>
        public int Recommendation { get; set; }
        public string RecommendationName { get; set; } = string.Empty;
        public string DispatchNumber { get; set; } = string.Empty;
        public DateTime DispatchDate { get; set; }
        public string? ReplyNumber { get; set; }
        public DateTime? ReplyDate { get; set; }
        public bool ReplyIsVerbal { get; set; }
        public int? CentralDecision { get; set; }
        public string? CentralDecisionName { get; set; }
        public string? Notes { get; set; }
        /// <summary>المرحلة (StudyDiwanStage) واسمها: تفصيل status وأين المعاملة الآن</summary>
        public int Stage { get; set; }
        public string StageName { get; set; } = string.Empty;
        /// <summary>رقم الجولة الحالية (يزيد مع كل صادر جديد بعد رفض مركزي)</summary>
        public int RoundNumber { get; set; }
        /// <summary>الجولات المغلقة بالترتيب: صف لكل إحالة من رئيس الفرع</summary>
        public List<StudyDiwanRoundDto> Rounds { get; set; } = [];
        /// <summary>يصدر أمر البدء منها (معتمدة بقرار موافقة، والتوصية ليست «غير متاح»، ولا أمر بدء للرد)</summary>
        public bool CanCreateStartOrder { get; set; }
        /// <summary>رئيس الفرع: يحيلها إلى مدير المشاريع بموافقة أو برفض (Refer)، أو يعيدها إلى الديوان (Return)</summary>
        public bool CanRefer { get; set; }
        public bool CanReturn { get; set; }
        /// <summary>مدير المشاريع: يختار التعديل التخطيطي أو الفني بعد الرفض المركزي (RequestRevision)</summary>
        public bool CanRequestRevision { get; set; }
    }
}
