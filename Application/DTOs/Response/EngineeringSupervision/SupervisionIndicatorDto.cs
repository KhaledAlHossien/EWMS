namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionIndicatorDto
    {
        /// <summary>ثابت لا يتغير؛ ومؤشر المبلغ يتكرر بمفتاحه لكل عملة</summary>
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        /// <summary>count عدد، amount مبلغ بعملته، percent نسبة، days أيام</summary>
        public string Unit { get; set; } = string.Empty;
        public int? Currency { get; set; }
        public string? CurrencyName { get; set; }
        /// <summary>فارغة = لا بيانات يُحسب منها (متوسط بلا سجلات)</summary>
        public decimal? Value { get; set; }
        /// <summary>قيمة الفترة السابقة؛ فارغة لما هو «الآن»</summary>
        public decimal? Previous { get; set; }
        /// <summary>التغيّر عن الفترة السابقة %؛ فارغ إن كانت صفراً أو بلا بيانات</summary>
        public decimal? ChangePercent { get; set; }
        /// <summary>كما هو الآن، لا يتبع الفترة</summary>
        public bool IsSnapshot { get; set; }
        /// <summary>الزيادة: true تحسّن، false تراجع، فارغ محايدة</summary>
        public bool? HigherIsBetter { get; set; }
        /// <summary>توزع القيمة</summary>
        public List<SupervisionIndicatorItemDto> Items { get; set; } = [];
    }
}
