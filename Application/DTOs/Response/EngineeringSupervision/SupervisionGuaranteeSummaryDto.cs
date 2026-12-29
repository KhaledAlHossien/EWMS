namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>التأمينات المحجوزة لنوع وعملة؛ المبالغ لا تُحوَّل بين العملات</summary>
    public class SupervisionGuaranteeSummaryDto
    {
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
        public int HeldCount { get; set; }
        public decimal HeldAmount { get; set; }
        /// <summary>تنتهي ضمن مدة اللوحة وما زالت لازمة: تُمدَّد</summary>
        public int ExpiringCount { get; set; }
        public decimal ExpiringAmount { get; set; }
        /// <summary>انتهت وما زالت لازمة</summary>
        public int ExpiredCount { get; set; }
        public decimal ExpiredAmount { get; set; }
        /// <summary>انتهت الحاجة إليها (عرض خرج من المنافسة، أو عقد انتهى أمره): تنتظر قرار الإفراج أو المصادرة</summary>
        public int ReleasableCount { get; set; }
        public decimal ReleasableAmount { get; set; }
    }
}
