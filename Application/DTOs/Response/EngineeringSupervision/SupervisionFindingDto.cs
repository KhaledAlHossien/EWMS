namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>ملاحظة ميدانية بمرجعها الثابت، تُرحَّل من زيارة إلى زيارة حتى تُغلق بدليل</summary>
    public class SupervisionFindingDto
    {
        public int Id { get; set; }
        /// <summary>1، 2، 3… داخل العقد</summary>
        public int RefNumber { get; set; }
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public int ContractId { get; set; }
        public string? ContractNumber { get; set; }
        public string ContractTitle { get; set; } = string.Empty;
        public string ContractorName { get; set; } = string.Empty;

        /// <summary>الزيارة التي فُتحت فيها</summary>
        public int OpenedInDocumentId { get; set; }
        public string OpenedInNumber { get; set; } = string.Empty;
        public DateTime OpenedAt { get; set; }

        public int? ContractItemId { get; set; }
        public string? ContractItemCode { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? Location { get; set; }
        public int Priority { get; set; }
        public string PriorityName { get; set; } = string.Empty;
        public string? CorrectiveAction { get; set; }
        public string? ResponsibleParty { get; set; }
        /// <summary>الموعد الأول، والموعد المعمول به بعد المتابعات</summary>
        public DateTime? FirstDueDate { get; set; }
        public DateTime? DueDate { get; set; }

        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        /// <summary>مفتوحة وفات موعدها، وكم يوماً</summary>
        public bool IsOverdue { get; set; }
        public int OverdueDays { get; set; }
        public int? ClosedInDocumentId { get; set; }
        public string? ClosedInNumber { get; set; }
        public DateTime? ClosedAt { get; set; }

        public int FollowUpsCount { get; set; }
        public int PhotosCount { get; set; }
        /// <summary>في التفاصيل فقط: متابعاتها بترتيب زياراتها، وصورها من كل الزيارات</summary>
        public List<SupervisionFindingFollowUpDto> FollowUps { get; set; } = [];
        public List<SupervisionAttachmentDto> Photos { get; set; } = [];
    }
}
