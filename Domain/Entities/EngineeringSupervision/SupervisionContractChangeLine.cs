namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// سطر في أمر تغيير: زيادة أو نقص في بند من العقد بسعره نفسه، أو بند جديد بسعر معلَّل. البند الجديد يُضاف إلى بنود العقد عند
    /// أرشفة الأمر، ويُحذف منها إن أُعيد مسودة.
    /// </summary>
    public class SupervisionContractChangeLine
    {
        public int Id { get; set; }

        public int ChangeId { get; set; }
        public SupervisionContractChange Change { get; set; } = null!;
        public int SortOrder { get; set; }

        /// <summary>فارغ لبند جديد لم يُؤرشف أمره بعد</summary>
        public int? ContractItemId { get; set; }
        public SupervisionContractItem? ContractItem { get; set; }

        /// <summary>للبند الجديد: أصله في جدول الكميات إن كان منه، ونصه. وبند العقد نصه في العقد فتبقى فارغة (قيد CHECK)</summary>
        public int? BoqItemId { get; set; }
        public SupervisionBoqItem? BoqItem { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public string? Unit { get; set; }

        /// <summary>الزيادة (+) أو النقص (−)</summary>
        public decimal QuantityChange { get; set; }
        /// <summary>كمية البند قبل هذا الأمر</summary>
        public decimal QuantityBefore { get; set; }
        /// <summary>سعر العقد نفسه؛ أو سعر البند الجديد كما كُتب</summary>
        public decimal UnitPrice { get; set; }
        /// <summary>تعليل سعر البند الجديد</summary>
        public string? PriceReason { get; set; }

        public bool IsNew => Description != null;
    }
}
