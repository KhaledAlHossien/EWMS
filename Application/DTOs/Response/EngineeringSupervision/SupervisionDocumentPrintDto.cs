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

        // ==================== المشروع (فارغ لقراري لجنتي الفض 60 و61) ====================
        public string? OwnerName { get; set; }
        public string? SubOwnerName { get; set; }
        public string? ExecutingBranchName { get; set; }
        public string? SiteName { get; set; }
        public string? GovernorateName { get; set; }
        public string? Area { get; set; }
        /// <summary>طبيعة المشروع</summary>
        public string? WorkTypeName { get; set; }
        public string? ExecutionOrderNumber { get; set; }
        public DateTime? ExecutionOrderDate { get; set; }

        /// <summary>كتاب انتهاء أعمال العقد (رقم ورقته وإلا رقم النظام)</summary>
        public string? EndOfWorksNumber { get; set; }
        public DateTime? EndOfWorksDate { get; set; }

        /// <summary>
        /// «مرحلة المشروع» على الورقة: حالة العقد في تاريخ الوثيقة، محسوبة من تواريخه، فلا تتغير بما جرى بعدها. null = لا عقد
        /// </summary>
        public int? ContractStatusAtDate { get; set; }
        public string? ContractStatusAtDateName { get; set; }
        /// <summary>مدة العقد وإنجازه التعاقدي في تاريخ الوثيقة: بأوامر التغيير التي اعتُمدت حتى ذلك اليوم وحدها</summary>
        public int? DurationDaysAtDate { get; set; }
        public DateTime? PlannedEndAtDate { get; set; }

        /// <summary>التواقيع بترتيبها على الورقة</summary>
        public List<SupervisionPrintSignatureDto> Signatures { get; set; } = [];
    }
}
