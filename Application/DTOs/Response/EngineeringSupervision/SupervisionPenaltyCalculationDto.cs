namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>حساب غرامة التأخير بكل أرقامه كما تُكتب في الكتاب</summary>
    public class SupervisionPenaltyCalculationDto
    {
        /// <summary>الإنجاز التعاقدي، وآخر يوم في التأخير (الانتهاء الفعلي)</summary>
        public DateTime DelayFrom { get; set; }
        public DateTime DelayTo { get; set; }
        public int CalendarDays { get; set; }
        public int FridayDays { get; set; }
        /// <summary>من أوامر التغيير المعتمدة (عدا أيام الجمعة)</summary>
        public int JustifiedDays { get; set; }
        /// <summary>أيام التأخير الفعلية = التقويمية − الجمعة − المبررة</summary>
        public int EffectiveDays { get; set; }
        /// <summary>النسبة عن كل يوم، وتتضاعف كل كم يوماً (null = لا تتضاعف)، والسقف: من شروط العقد</summary>
        public decimal DailyPercent { get; set; }
        public int? DoublesEveryDays { get; set; }
        public decimal CapPercent { get; set; }
        /// <summary>النسبة المطبَّقة بعد السقف، وهل بلغته</summary>
        public decimal AppliedPercent { get; set; }
        public bool IsCapped { get; set; }
        /// <summary>بعد أوامر التغيير</summary>
        public decimal ContractValue { get; set; }
        public decimal? StatementsTotal { get; set; }
        /// <summary>الأكبر بينهما</summary>
        public decimal BaseAmount { get; set; }
        /// <summary>الغرامة بعملة العقد</summary>
        public decimal Amount { get; set; }
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
    }
}
