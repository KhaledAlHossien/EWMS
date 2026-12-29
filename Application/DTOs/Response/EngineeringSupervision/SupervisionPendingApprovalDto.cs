namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>توقيع جاء دوره وينتظر المستخدم</summary>
    public class SupervisionPendingApprovalDto
    {
        /// <summary>رقم التوقيع (SupervisionApprovals/Decide)</summary>
        public int Id { get; set; }
        /// <summary>بأي صفة: رئيس الفرع، المالية، عضو اللجنة…</summary>
        public string Capacity { get; set; } = string.Empty;
        public int SignatureKind { get; set; }
        public int? Role { get; set; }
        public string? Title { get; set; }
        /// <summary>مخالصة قسم: تقبل ملاحظة وحسماً</summary>
        public bool IsClearance { get; set; }

        public int DocumentId { get; set; }
        public int DocumentKind { get; set; }
        public string DocumentKindName { get; set; } = string.Empty;
        public string DocumentNumber { get; set; } = string.Empty;
        public DateTime DocumentDate { get; set; }

        /// <summary>فارغة لقراري لجنتي الفض</summary>
        public int? ProjectId { get; set; }
        public string? ProjectCode { get; set; }
        public string? ProjectName { get; set; }
        public int? ContractId { get; set; }
        public string? ContractNumber { get; set; }
        public string? ContractTitle { get; set; }
        public string? ContractorName { get; set; }
        /// <summary>لوثائق التعاقد</summary>
        public int? TenderId { get; set; }
        public string? TenderNumber { get; set; }
        public string? TenderTitle { get; set; }

        /// <summary>ينتظر منذ: آخر توقيع قبله، وإلا الإرسال</summary>
        public DateTime WaitingSince { get; set; }
        /// <summary>أيام الانتظار</summary>
        public int WaitingDays { get; set; }
    }
}
