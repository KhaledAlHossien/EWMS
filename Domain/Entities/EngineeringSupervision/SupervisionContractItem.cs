namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// بند تعاقد عليه المقاول بسعره هو. اختياري: يُقبل عقد بقيمة إجمالية فقط. الكود والوصف والوحدة نسخة من بند جدول
    /// الكميات إن رُبط به، ويبقى العقد مقروءاً وحده.
    /// </summary>
    public class SupervisionContractItem
    {
        public int Id { get; set; }

        public int ContractId { get; set; }
        public SupervisionContract Contract { get; set; } = null!;

        /// <summary>أصله في جدول الكميات — null = بند خاص بالعقد</summary>
        public int? BoqItemId { get; set; }
        public SupervisionBoqItem? BoqItem { get; set; }

        public int SortOrder { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        /// <summary>الكمية المتعاقد عليها أصلاً (صفر لبند أضافه أمر تغيير)</summary>
        public decimal Quantity { get; set; }
        /// <summary>ما زادته أوامر التغيير المؤرشفة أو أنقصته</summary>
        public decimal QuantityChange { get; set; }
        /// <summary>الكمية بعد أوامر التغيير (في الذاكرة؛ والاستعلام يجمع الحقلين)</summary>
        public decimal CurrentQuantity => Quantity + QuantityChange;
        /// <summary>السعر الإفرادي في العقد</summary>
        public decimal UnitPrice { get; set; }
    }
}
