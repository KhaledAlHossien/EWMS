namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>نموذج ورقي للطباعة: ترويسة (الرقم، فرع الدراسة، التاريخ الميلادي والهجري) + المستند كاملاً + التواقيع. يُملأ واحد فقط من المستندات الخمسة</summary>
    public class StudyPrintDto
    {
        public string DocumentType { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Number { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public DateTime DocumentDate { get; set; }
        /// <summary>التاريخ الهجري yyyy/MM/dd بقاعدة طباعة الإجازة (VacationRules.HijriDayOffset)</summary>
        public string DocumentDateHijri { get; set; } = string.Empty;
        /// <summary>CDA فقط: رقم أمر بدء المشروع</summary>
        public string? StartOrderNumber { get; set; }
        public StudyRequestDto? Request { get; set; }
        public StudyAssignmentDto? Assignment { get; set; }
        public StudyResponseDto? Response { get; set; }
        public StudyStartOrderDto? StartOrder { get; set; }
        public DesignApprovalDto? DesignApproval { get; set; }
        public StudyDiwanTransactionDto? DiwanTransaction { get; set; }
        public List<StudyPrintSignatureDto> Signatures { get; set; } = [];
    }
}
