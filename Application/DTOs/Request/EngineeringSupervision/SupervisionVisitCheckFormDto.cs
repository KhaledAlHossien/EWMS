namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionVisitCheckFormDto
    {
        /// <summary>بند العقد الذي يخصه الفحص (اختياري)</summary>
        public int? ContractItemId { get; set; }
        /// <summary>العمل أو المادة وموقعها</summary>
        public string Subject { get; set; } = string.Empty;
        /// <summary>الفحص أو المستند المرجعي</summary>
        public string? Reference { get; set; }
        /// <summary>1 مطابق، 3 غير مطابق، 5 يلزم فحص</summary>
        public int Result { get; set; }
        /// <summary>الملاحظة التي تعالجه: ترتيبها في findings من هذا النموذج (يبدأ من 0)، أو رقم ملاحظة سابقة على العقد</summary>
        public int? FindingIndex { get; set; }
        public int? FindingId { get; set; }
    }
}
