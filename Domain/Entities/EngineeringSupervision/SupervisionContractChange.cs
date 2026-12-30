using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// أمر تغيير على عقد: كميات بنوده وبنود جديدة (أو مبلغ لعقد بلا بنود)، ومعها تمديد مدة أو أيام مبررة. يسري بآخر توقيع، ثم يصدر
    /// عنه ملحق العقد. أرقامه المحسوبة تُحفظ يوم اعتماده فيُطبع بعد سنين كما كان.
    /// </summary>
    public class SupervisionContractChange
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>ترتيب الأمر بين أوامر العقد المعتمدة (1، 2…)؛ فارغ حتى يُعتمد. آخرها وحده يُعاد مسودة</summary>
        public int? Sequence { get; set; }

        public SupervisionChangeRequester RequestedBy { get; set; }
        public string Reason { get; set; } = string.Empty;

        /// <summary>مجموع بنوده؛ أو ما كُتب (±) لعقد بقيمة إجمالية بلا بنود</summary>
        public decimal ValueChange { get; set; }
        /// <summary>تمديد المدة (سالب = تقصيرها)، ولا يجتمع مع أيام مبررة: كلاهما ينقص التأخير فيُحسب مرتين (قيد CHECK)</summary>
        public int ExtensionDays { get; set; }
        /// <summary>أيام مبررة لا تمدّد العقد، وتُطرح من أيام الغرامة</summary>
        public int JustifiedDays { get; set; }

        /// <summary>القرار الاستثنائي الذي يجيز تجاوز الحد، وتعليله (معاً أو لا شيء)</summary>
        public string? ExceptionalDecision { get; set; }
        public string? ExceptionalReason { get; set; }

        /// <summary>قيمة العقد ومدته قبله، وما زاد عن الأصل وما نقص معه: تُحسب من جديد حتى اعتماده</summary>
        public decimal ValueBefore { get; set; }
        public int DurationBefore { get; set; }
        public decimal IncreasesAfter { get; set; }
        public decimal DecreasesAfter { get; set; }

        public List<SupervisionContractChangeLine> Lines { get; set; } = [];
    }
}
