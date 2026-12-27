namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>ما تشترك فيه مطبوعات الإشراف كلها؛ وتفاصيل النوع من صفحته (Get)</summary>
    public class SupervisionDocumentPrintDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        /// <summary>فرع الإشراف في الترويسة</summary>
        public string BranchName { get; set; } = string.Empty;
        /// <summary>تاريخ الوثيقة الهجري (yyyy/MM/dd)</summary>
        public string DocumentDateHijri { get; set; } = string.Empty;

        // ==================== المشروع ====================
        public string OwnerName { get; set; } = string.Empty;
        public string? SubOwnerName { get; set; }
        public string ExecutingBranchName { get; set; } = string.Empty;
        public string? SiteName { get; set; }
        public string GovernorateName { get; set; } = string.Empty;
        public string? Area { get; set; }
        /// <summary>طبيعة المشروع</summary>
        public string WorkTypeName { get; set; } = string.Empty;
        public string ExecutionOrderNumber { get; set; } = string.Empty;
        public DateTime ExecutionOrderDate { get; set; }

        /// <summary>كتاب انتهاء أعمال العقد (رقم ورقته وإلا رقم النظام)</summary>
        public string? EndOfWorksNumber { get; set; }
        public DateTime? EndOfWorksDate { get; set; }

        /// <summary>التواقيع بترتيبها على الورقة</summary>
        public List<SupervisionPrintSignatureDto> Signatures { get; set; } = [];
    }
}
