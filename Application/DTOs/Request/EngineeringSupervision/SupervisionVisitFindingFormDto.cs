namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>ملاحظة فُتحت في هذه الزيارة</summary>
    public class SupervisionVisitFindingFormDto
    {
        /// <summary>فارغ = ملاحظة جديدة تأخذ المرجع التالي في العقد</summary>
        public int? Id { get; set; }
        public int? ContractItemId { get; set; }
        /// <summary>التحدي أو الملاحظة</summary>
        public string Description { get; set; } = string.Empty;
        public string? Location { get; set; }
        /// <summary>1 عاجلة، 2 عادية</summary>
        public int Priority { get; set; }
        /// <summary>الإجراء التصحيحي المطلوب</summary>
        public string? CorrectiveAction { get; set; }
        /// <summary>المسؤول أو القسم</summary>
        public string? ResponsibleParty { get; set; }
        /// <summary>موعد المعالجة</summary>
        public DateTime? DueDate { get; set; }
    }
}
