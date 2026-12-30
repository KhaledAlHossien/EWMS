namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>عملية التعاقد التي تخصها وثيقة</summary>
    public class SupervisionDocumentTenderDto
    {
        public int Id { get; set; }
        public string Number { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int Path { get; set; }
        public string PathName { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        /// <summary>لمحضر الجلسة: 1 الوثائق، 2 الفني، 3 المالي</summary>
        public int? Phase { get; set; }
        public string? PhaseName { get; set; }
        /// <summary>أُدخل سعر لأحد عروضها</summary>
        public bool HasPrices { get; set; }
        /// <summary>لكتاب الترسية: حالة العرض الذي يرسي عليه، وحالة احتياطه، الآن</summary>
        public int? WinnerStatus { get; set; }
        public int? ReserveStatus { get; set; }
        /// <summary>مهلة الفائز (لإخطار مؤرشف: فارغة إن كان لترسية انسحب فائزها)</summary>
        public DateTime? AwardDeadline { get; set; }
        /// <summary>لإخطار الترسية وحده: كتاب الترسية الذي يُخطر به</summary>
        public SupervisionDocumentAwardDto? Award { get; set; }
    }
}
