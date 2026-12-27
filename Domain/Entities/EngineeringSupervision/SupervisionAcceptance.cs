using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// محضر لجنة الاستلام المؤقت (PC_01_02) أو النهائي (PC_06_02). أرشفة المقبول منهما تنقل العقد إلى «مستلم مؤقتاً» بفترة ضمانه أو
    /// «مستلم نهائياً». مخالصات الأقسام السبعة سطور في تواقيع الوثيقة بملاحظاتها وحسومها.
    /// </summary>
    public class SupervisionAcceptance
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>قرار تشكيل اللجنة: أعضاؤه هم من يوقّع المحضر</summary>
        public int CommitteeDocumentId { get; set; }
        public SupervisionDocument CommitteeDocument { get; set; } = null!;

        /// <summary>يوم كشف اللجنة</summary>
        public DateTime InspectionDate { get; set; }
        public SupervisionAcceptanceResult Result { get; set; }
        /// <summary>ملاحظات وقرار لجنة الاستلام</summary>
        public string? CommitteeNotes { get; set; }

        /// <summary>فترة الضمان كما حددها محضر الاستلام المؤقت (فارغة في النهائي وفي المرفوض)</summary>
        public DateTime? WarrantyStart { get; set; }
        public DateTime? WarrantyEnd { get; set; }

        /// <summary>كتاب مطالبة المقاول بالاستلام النهائي</summary>
        public string? ClaimNumber { get; set; }
        public DateTime? ClaimDate { get; set; }

        /// <summary>من يوقّع المحضر على الورق: المقاول ومندوب الجهة المالكة</summary>
        public string? ContractorSignerName { get; set; }
        public string? OwnerDelegateName { get; set; }
    }
}
