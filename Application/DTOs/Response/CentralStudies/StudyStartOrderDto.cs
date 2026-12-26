namespace Application.DTOs.Response.CentralStudies
{
    public class StudyStartOrderDto : StudyDocumentDtoBase
    {
        /// <summary>معاملة الديوان التي صدر منها الأمر (الأوامر الأقدم من المعاملات بلا معاملة)</summary>
        public int? DiwanTransactionId { get; set; }
        public string? DiwanTransactionNumber { get; set; }
        public int Id { get; set; }
        public int ResponseId { get; set; }
        public int AssignmentId { get; set; }
        public string AssignmentNumber { get; set; } = string.Empty;
        public string? ProjectCode { get; set; }
        public int RequestId { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int CompetentDepartmentId { get; set; }
        public string CompetentDepartmentName { get; set; } = string.Empty;
        /// <summary>null حين المدير من خارج النظام؛ ProjectManagerName = اسم الموظف أو الاسم من خارج النظام</summary>
        public int? ProjectManagerUserId { get; set; }
        public string ProjectManagerName { get; set; } = string.Empty;
        public string? ExternalManagerName { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public DateTime StudyStartDate { get; set; }
        public DateTime StudyDeadline { get; set; }
        public string? ProjectName { get; set; }
        /// <summary>الكوادر مرتبة بالاختصاص (كـ staffEstimates في الرد)</summary>
        public List<ResponseStaffDto> Staff { get; set; } = [];
        public List<StudyItemDto> Resources { get; set; } = [];
        public bool CanCreateProject { get; set; }
    }
}
