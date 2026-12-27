using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>سطر في جدول «متابعة الجودة والمطابقة»: العمل أو المادة التي فُحصت ونتيجتها، وما يفتح منها ملاحظة</summary>
    public class SupervisionVisitCheck
    {
        public int Id { get; set; }

        public int VisitId { get; set; }
        public SupervisionVisit Visit { get; set; } = null!;

        public int SortOrder { get; set; }
        /// <summary>بند العقد الذي يخصه الفحص (اختياري)</summary>
        public int? ContractItemId { get; set; }
        public SupervisionContractItem? ContractItem { get; set; }
        /// <summary>العمل أو المادة وموقعها</summary>
        public string Subject { get; set; } = string.Empty;
        /// <summary>الفحص أو المستند المرجعي</summary>
        public string? Reference { get; set; }
        public SupervisionCheckResult Result { get; set; }
        /// <summary>الملاحظة التي تعالج عدم المطابقة</summary>
        public int? FindingId { get; set; }
        public SupervisionFinding? Finding { get; set; }
    }
}
